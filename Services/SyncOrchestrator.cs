using System.Diagnostics;
using System.Text.Json;
using MauiApp1;
using MES.Dashboard.Application.Tasks.Contracts;
using MES.Dashboard.Infrastructure.Persistence.Models;
using Microsoft.Extensions.Logging;

namespace MauiApp1.Services;

public sealed class SyncOrchestrator(
    DatabaseService databaseService,
    SyncFeatureOptions options,
    IConflictInboxService conflictInboxService,
    IAttachmentSyncService attachmentSyncService,
    ISyncApiClient syncApiClient,
    ISyncTelemetryService telemetryService,
    ILogger<SyncOrchestrator> logger) : ISyncOrchestrator, IDisposable
{
    private const string CursorKey = "sync.tasks.cursor";
    private readonly SyncFeatureOptions _options = options;
    private readonly SemaphoreSlim _runGate = new(1, 1);
    private Timer? _timer;
    private bool _started;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_started || !_options.SyncEnabled)
        {
            return;
        }

        _started = true;

        await RunOnceAsync(cancellationToken);

        var intervalSeconds = Math.Max(_options.SyncIntervalSeconds, 10);
        _timer = new Timer(_ => _ = SafeRunAsync(), null, TimeSpan.FromSeconds(intervalSeconds), TimeSpan.FromSeconds(intervalSeconds));
    }

    public Task TriggerManualSyncAsync(CancellationToken cancellationToken = default) => RunOnceAsync(cancellationToken);

    public async Task RunOnceAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.SyncEnabled || string.IsNullOrWhiteSpace(_options.SyncApiBaseUrl))
        {
            return;
        }

        if (!await _runGate.WaitAsync(0, cancellationToken))
        {
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await RefreshQueueDepthsAsync(cancellationToken);
            await PushPendingAsync(cancellationToken);
            await attachmentSyncService.ProcessPendingAsync(cancellationToken);
            await PullAndApplyAsync(cancellationToken);
            await attachmentSyncService.ProcessPendingAsync(cancellationToken);
            await RefreshQueueDepthsAsync(cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordRun(stopwatch.Elapsed, success: true);
        }
        catch
        {
            stopwatch.Stop();
            telemetryService.RecordRun(stopwatch.Elapsed, success: false);
            throw;
        }
        finally
        {
            _runGate.Release();
        }
    }

    private async Task SafeRunAsync()
    {
        try
        {
            await RunOnceAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Periodic sync execution failed.");
        }
    }

    private async Task PushPendingAsync(CancellationToken cancellationToken)
    {
        var conn = await databaseService.GetConnectionAsync();

        while (true)
        {
            var batchSize = Math.Max(_options.PushBatchSize, 1);
            var outboxItems = await conn.Table<OutboxItem>()
                .Where(x => x.Status == "Pending")
                .OrderBy(x => x.CreatedAt)
                .Take(batchSize)
                .ToListAsync();

            if (outboxItems.Count == 0)
            {
                return;
            }

            var byOutbox = outboxItems.ToDictionary(x => x.OutboxId, x => x);

            var request = new ClientSyncPushRequestDto
            {
                BatchId = Guid.NewGuid(),
                ClientId = string.IsNullOrWhiteSpace(_options.SyncClientId) ? "maui-client" : _options.SyncClientId,
                Changes = outboxItems.Select(MapOutboxToChange).ToList()
            };

            var response = await syncApiClient.PostJsonAsync<ClientSyncPushRequestDto, ClientSyncPushResponseDto>(
                "api/v1/sync/push",
                request,
                cancellationToken);

            await conn.RunInTransactionAsync(sqlConn =>
            {
                var byTask = response.Results
                    .Where(x => x.Outcome == "Applied" && !string.IsNullOrWhiteSpace(x.ServerRowVersion))
                    .ToDictionary(x => x.TaskId, x => x.ServerRowVersion!, EqualityComparer<Guid>.Default);

                foreach (var result in response.Results)
                {
                    if (!byOutbox.TryGetValue(result.OperationId, out var outbox))
                    {
                        continue;
                    }

                    var nextStatus = result.Outcome switch
                    {
                        "Applied" => "Processed",
                        "Conflict" => "Conflict",
                        "Rejected" => "Rejected",
                        _ => "Rejected"
                    };

                    sqlConn.Execute(
                        "UPDATE Outbox SET Status = ?, ProcessedAt = ?, RetryCount = ? WHERE OutboxId = ?",
                        nextStatus,
                        DateTime.UtcNow,
                        nextStatus == "Processed" ? outbox.RetryCount : outbox.RetryCount + 1,
                        outbox.OutboxId);

                    if (nextStatus == "Processed")
                    {
                        sqlConn.Execute("DELETE FROM ConflictInbox WHERE TaskId = ?", result.TaskId);
                    }
                }

                foreach (var pair in byTask)
                {
                    sqlConn.Execute("UPDATE Tasks SET ServerRowVersion = ? WHERE TaskId = ?", pair.Value, pair.Key);
                }
            });

            foreach (var result in response.Results.Where(x => x.Outcome == "Conflict"))
            {
                if (!byOutbox.TryGetValue(result.OperationId, out var outbox))
                {
                    continue;
                }

                await conflictInboxService.StoreConflictAsync(new ConflictInboxEntry
                {
                    ConflictId = Guid.NewGuid(),
                    TaskId = result.TaskId,
                    OutboxId = outbox.OutboxId,
                    Status = "Open",
                    OperationType = outbox.OperationType,
                    Message = result.Message,
                    ConflictFieldsJson = JsonSerializer.Serialize(result.ConflictFields),
                    LocalPayloadJson = outbox.PayloadJson,
                    ServerPayloadJson = result.ServerTask is null ? null : JsonSerializer.Serialize(result.ServerTask),
                    ServerRowVersion = result.ServerRowVersion,
                    Actor = ExtractActor(outbox),
                    CreatedAt = DateTime.UtcNow
                });
                telemetryService.RecordConflict();
            }

            if (response.Results.All(x => x.Outcome != "Applied"))
            {
                return;
            }
        }
    }

    private async Task PullAndApplyAsync(CancellationToken cancellationToken)
    {
        var conn = await databaseService.GetConnectionAsync();
        var cursor = await GetSyncStateAsync(conn, CursorKey, cancellationToken) ?? "0";

        while (true)
        {
            var pullRequest = new ClientSyncPullRequestDto
            {
                Cursor = cursor,
                MaxItems = Math.Max(_options.PullPageSize, 1)
            };

            var pullResponse = await syncApiClient.PostJsonAsync<ClientSyncPullRequestDto, ClientSyncPullResponseDto>(
                "api/v1/sync/pull",
                pullRequest,
                cancellationToken);

            await conn.RunInTransactionAsync(sqlConn =>
            {
                foreach (var delta in pullResponse.Tasks)
                {
                    if (HasPendingTaskState(sqlConn, delta.TaskId))
                    {
                        continue;
                    }

                    var existing = sqlConn.Find<TaskItem>(delta.TaskId);
                    if (existing is null)
                    {
                        sqlConn.Insert(new TaskItem
                        {
                            TaskId = delta.TaskId,
                            Title = delta.Title,
                            Status = delta.Status,
                            Priority = delta.Priority,
                            Owner = delta.Owner,
                            ToolId = delta.ToolId,
                            LotId = delta.LotId,
                            CreatedAt = delta.CreatedAt,
                            DueDate = delta.DueDate,
                            ShortRemark = delta.ShortRemark,
                            Type = delta.Type,
                            Category = delta.Category,
                            Team = delta.Team,
                            Shift = delta.Shift,
                            ServerRowVersion = delta.RowVersion
                        });
                    }
                    else
                    {
                        existing.Title = delta.Title;
                        existing.Status = delta.Status;
                        existing.Priority = delta.Priority;
                        existing.Owner = delta.Owner;
                        existing.ToolId = delta.ToolId;
                        existing.LotId = delta.LotId;
                        existing.CreatedAt = delta.CreatedAt;
                        existing.DueDate = delta.DueDate;
                        existing.ShortRemark = delta.ShortRemark;
                        existing.Type = delta.Type;
                        existing.Category = delta.Category;
                        existing.Team = delta.Team;
                        existing.Shift = delta.Shift;
                        existing.ServerRowVersion = delta.RowVersion;
                        sqlConn.Update(existing);
                    }

                    sqlConn.Execute("DELETE FROM Tombstones WHERE EntityType = 'Task' AND EntityId = ?", delta.TaskId);
                }

                if (_options.AttachmentSyncEnabled)
                {
                    foreach (var attachment in pullResponse.Attachments)
                    {
                        if (HasPendingTaskState(sqlConn, attachment.TaskId) || HasPendingAttachmentState(sqlConn, attachment.AttachmentId))
                        {
                            continue;
                        }

                        var existingAttachment = sqlConn.Find<TaskAttachment>(attachment.AttachmentId);
                        var expectedPath = GetAttachmentLocalPath(attachment.AttachmentId, attachment.FileName);
                        var shouldQueueDownload = existingAttachment is null
                            || string.IsNullOrWhiteSpace(existingAttachment.StoragePath)
                            || !File.Exists(existingAttachment.StoragePath)
                            || !string.Equals(existingAttachment.ContentHashSha256, attachment.ContentHashSha256, StringComparison.OrdinalIgnoreCase);

                        if (existingAttachment is null)
                        {
                            sqlConn.Insert(new TaskAttachment
                            {
                                AttachmentId = attachment.AttachmentId,
                                TaskId = attachment.TaskId,
                                FileName = attachment.FileName,
                                StoragePath = expectedPath,
                                ContentType = attachment.MimeType,
                                SizeBytes = attachment.SizeBytes,
                                ContentHashSha256 = attachment.ContentHashSha256,
                                CreatedAt = attachment.CreatedAt,
                                ServerUpdatedAt = attachment.UpdatedAt
                            });
                        }
                        else
                        {
                            existingAttachment.TaskId = attachment.TaskId;
                            existingAttachment.FileName = attachment.FileName;
                            existingAttachment.StoragePath = string.IsNullOrWhiteSpace(existingAttachment.StoragePath) ? expectedPath : existingAttachment.StoragePath;
                            existingAttachment.ContentType = attachment.MimeType;
                            existingAttachment.SizeBytes = attachment.SizeBytes;
                            existingAttachment.ContentHashSha256 = attachment.ContentHashSha256;
                            existingAttachment.CreatedAt = attachment.CreatedAt;
                            existingAttachment.ServerUpdatedAt = attachment.UpdatedAt;
                            sqlConn.Update(existingAttachment);
                        }

                        if (shouldQueueDownload)
                        {
                            var existingQueue = sqlConn.Table<AttachmentQueueItem>()
                                .Where(x => x.AttachmentId == attachment.AttachmentId && x.OperationType == "Download" && x.Status != "Processed")
                                .FirstOrDefault();

                            if (existingQueue is null)
                            {
                                sqlConn.Insert(new AttachmentQueueItem
                                {
                                    QueueId = Guid.NewGuid(),
                                    AttachmentId = attachment.AttachmentId,
                                    TaskId = attachment.TaskId,
                                    OperationType = "Download",
                                    LocalPath = expectedPath,
                                    PayloadJson = JsonSerializer.Serialize(new AttachmentQueuePayloadDto
                                    {
                                        AttachmentId = attachment.AttachmentId,
                                        TaskId = attachment.TaskId,
                                        FileName = attachment.FileName,
                                        MimeType = attachment.MimeType,
                                        SizeBytes = attachment.SizeBytes,
                                        ContentHashSha256 = attachment.ContentHashSha256,
                                        LocalPath = expectedPath,
                                        CreatedAt = attachment.CreatedAt
                                    }),
                                    FileName = attachment.FileName,
                                    MimeType = attachment.MimeType,
                                    SizeBytes = attachment.SizeBytes,
                                    HashSha256 = attachment.ContentHashSha256,
                                    Status = "Pending",
                                    CreatedAt = DateTime.UtcNow
                                });
                            }
                        }
                    }
                }

                foreach (var tombstone in pullResponse.Tombstones.Where(t => t.EntityType == "Task"))
                {
                    if (HasPendingTaskState(sqlConn, tombstone.EntityId))
                    {
                        continue;
                    }

                    var attachments = sqlConn.Table<TaskAttachment>().Where(x => x.TaskId == tombstone.EntityId).ToList();
                    foreach (var attachment in attachments)
                    {
                        if (File.Exists(attachment.StoragePath))
                        {
                            File.Delete(attachment.StoragePath);
                        }
                    }

                    sqlConn.Execute("DELETE FROM TaskAttachments WHERE TaskId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM TaskNotes WHERE TaskId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM TaskActivityLog WHERE TaskId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM Tasks WHERE TaskId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM Outbox WHERE EntityType = 'Task' AND EntityId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM Tombstones WHERE EntityType = 'Task' AND EntityId = ?", tombstone.EntityId);
                }

                foreach (var tombstone in pullResponse.Tombstones.Where(t => t.EntityType == "Attachment"))
                {
                    var existingAttachment = sqlConn.Find<TaskAttachment>(tombstone.EntityId);
                    if ((existingAttachment is not null && HasPendingTaskState(sqlConn, existingAttachment.TaskId))
                        || HasPendingAttachmentState(sqlConn, tombstone.EntityId))
                    {
                        continue;
                    }

                    if (existingAttachment is not null && File.Exists(existingAttachment.StoragePath))
                    {
                        File.Delete(existingAttachment.StoragePath);
                    }

                    sqlConn.Execute("DELETE FROM AttachmentQueue WHERE AttachmentId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM TaskAttachments WHERE AttachmentId = ?", tombstone.EntityId);
                    sqlConn.Execute("DELETE FROM Tombstones WHERE EntityType = 'Attachment' AND EntityId = ?", tombstone.EntityId);
                }

                UpsertSyncState(sqlConn, CursorKey, pullResponse.NextCursor);
            });

            cursor = pullResponse.NextCursor;
            if (!pullResponse.HasMore)
            {
                return;
            }
        }
    }

    private static string GetAttachmentLocalPath(Guid attachmentId, string fileName)
    {
        var folder = Path.Combine(FileSystem.AppDataDirectory, "task-attachments");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{attachmentId:N}{Path.GetExtension(fileName)}");
    }

    private async Task RefreshQueueDepthsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conn = await databaseService.GetConnectionAsync();
        var pendingOutbox = await conn.Table<OutboxItem>().Where(x => x.Status == "Pending" || x.Status == "Conflict").CountAsync();
        var pendingAttachments = await conn.Table<AttachmentQueueItem>().Where(x => x.Status == "Pending" || x.Status == "Failed").CountAsync();
        var openConflicts = await conn.Table<ConflictInboxItem>().Where(x => x.Status == "Open").CountAsync();
        telemetryService.RecordQueueDepths(pendingOutbox, pendingAttachments, openConflicts);
    }

    private static bool HasPendingTaskState(SQLite.SQLiteConnection sqlConn, Guid taskId)
    {
        var hasLocalPending = sqlConn.ExecuteScalar<int>(
            "SELECT COUNT(1) FROM Outbox WHERE EntityType = 'Task' AND EntityId = ? AND Status IN ('Pending','Conflict')",
            taskId) > 0;
        var hasOpenConflict = sqlConn.ExecuteScalar<int>(
            "SELECT COUNT(1) FROM ConflictInbox WHERE TaskId = ? AND Status = 'Open'",
            taskId) > 0;
        return hasLocalPending || hasOpenConflict;
    }

    private static bool HasPendingAttachmentState(SQLite.SQLiteConnection sqlConn, Guid attachmentId)
    {
        return sqlConn.ExecuteScalar<int>(
            "SELECT COUNT(1) FROM AttachmentQueue WHERE AttachmentId = ? AND Status IN ('Pending','Failed')",
            attachmentId) > 0;
    }

    private static ClientTaskChangeDto MapOutboxToChange(OutboxItem item)
    {
        if (item.OperationType.Equals("Delete", StringComparison.OrdinalIgnoreCase))
        {
            var payload = JsonSerializer.Deserialize<TaskDeleteOutboxPayloadDto>(item.PayloadJson)
                ?? throw new InvalidOperationException($"Invalid outbox payload for delete {item.OutboxId}.");

            return new ClientTaskChangeDto
            {
                OperationId = item.OutboxId,
                OperationType = "Delete",
                TaskId = payload.TaskId,
                BaseRowVersion = payload.BaseRowVersion,
                Actor = payload.Actor,
                ClientTimestampUtc = payload.UtcTimestamp,
                Task = null
            };
        }

        var upsertPayload = JsonSerializer.Deserialize<TaskOutboxPayloadDto>(item.PayloadJson)
            ?? throw new InvalidOperationException($"Invalid outbox payload for upsert {item.OutboxId}.");

        return new ClientTaskChangeDto
        {
            OperationId = item.OutboxId,
            OperationType = item.OperationType,
            TaskId = upsertPayload.TaskId,
            BaseRowVersion = upsertPayload.BaseRowVersion,
            Actor = upsertPayload.Actor,
            ClientTimestampUtc = upsertPayload.UtcTimestamp,
            BaseTask = upsertPayload.BaseTask,
            Task = new ClientTaskPayloadDto
            {
                Title = upsertPayload.Title,
                Status = upsertPayload.Status,
                Priority = upsertPayload.Priority,
                Owner = upsertPayload.Owner,
                ToolId = upsertPayload.ToolId,
                LotId = upsertPayload.LotId,
                CreatedAt = upsertPayload.CreatedAt,
                DueDate = upsertPayload.DueDate,
                ShortRemark = upsertPayload.ShortRemark,
                Type = upsertPayload.Type,
                Category = upsertPayload.Category,
                Team = upsertPayload.Team,
                Shift = upsertPayload.Shift
            }
        };
    }

    private static string ExtractActor(OutboxItem item)
    {
        if (item.OperationType.Equals("Delete", StringComparison.OrdinalIgnoreCase))
        {
            return JsonSerializer.Deserialize<TaskDeleteOutboxPayloadDto>(item.PayloadJson)?.Actor ?? "Unknown";
        }

        return JsonSerializer.Deserialize<TaskOutboxPayloadDto>(item.PayloadJson)?.Actor ?? "Unknown";
    }

    private static async Task<string?> GetSyncStateAsync(SQLite.SQLiteAsyncConnection conn, string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var row = await conn.FindAsync<SyncState>(key);
        return row?.Value;
    }

    private static void UpsertSyncState(SQLite.SQLiteConnection sqlConn, string key, string value)
    {
        var row = sqlConn.Find<SyncState>(key);
        if (row is null)
        {
            sqlConn.Insert(new SyncState
            {
                Key = key,
                Value = value,
                UpdatedAt = DateTime.UtcNow
            });
            return;
        }

        row.Value = value;
        row.UpdatedAt = DateTime.UtcNow;
        sqlConn.Update(row);
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _runGate.Dispose();
    }
}
