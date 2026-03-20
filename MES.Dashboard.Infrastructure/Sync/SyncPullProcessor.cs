using System.Text.Json;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Models;
using Microsoft.Extensions.Logging;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncPullProcessor(
    DatabaseService databaseService,
    SyncFeatureOptions options,
    IAppDataPathProvider appDataPathProvider,
    ISyncApiClient syncApiClient,
    ISyncCursorService syncCursorService,
    ISyncTelemetryService telemetryService,
    ILogger<SyncPullProcessor> logger) : ISyncPullProcessor
{
    private const string CursorKey = "sync.tasks.cursor";

    public async Task PullAndApplyAsync(CancellationToken cancellationToken = default)
    {
        var conn = await databaseService.GetConnectionAsync();
        var cursor = await syncCursorService.GetAsync(CursorKey, cancellationToken) ?? "0";
        var skippedTaskDeltas = 0;
        var skippedAttachmentDeltas = 0;
        var skippedTaskTombstones = 0;
        var skippedAttachmentTombstones = 0;

        while (true)
        {
            var pullRequest = new ClientSyncPullRequestDto
            {
                Cursor = cursor,
                MaxItems = Math.Max(options.PullPageSize, 1)
            };

            var pullResponse = await syncApiClient.PostJsonAsync<ClientSyncPullRequestDto, ClientSyncPullResponseDto>(
                "api/v1/sync/pull",
                pullRequest,
                cancellationToken);

            var filesPendingDelete = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await conn.RunInTransactionAsync(sqlConn =>
            {
                ApplyTaskDeltas(sqlConn, pullResponse.Tasks, ref skippedTaskDeltas);

                if (options.AttachmentSyncEnabled)
                {
                    ApplyAttachmentDeltas(sqlConn, pullResponse.Attachments, ref skippedAttachmentDeltas);
                }

                ApplyTaskTombstones(sqlConn, pullResponse.Tombstones.Where(t => t.EntityType == SyncEntityTypes.Task), filesPendingDelete, ref skippedTaskTombstones);
                ApplyAttachmentTombstones(sqlConn, pullResponse.Tombstones.Where(t => t.EntityType == SyncEntityTypes.Attachment), filesPendingDelete, ref skippedAttachmentTombstones);
            });

            DeleteFiles(filesPendingDelete);

            await syncCursorService.SetAsync(CursorKey, pullResponse.NextCursor, cancellationToken);
            cursor = pullResponse.NextCursor;

            if (!pullResponse.HasMore)
            {
                telemetryService.RecordSkippedItems(skippedTaskDeltas, skippedAttachmentDeltas, skippedTaskTombstones, skippedAttachmentTombstones);
                logger.LogInformation(
                    "Sync pull/apply summary. SkippedTaskDeltas={SkippedTaskDeltas} SkippedAttachmentDeltas={SkippedAttachmentDeltas} SkippedTaskTombstones={SkippedTaskTombstones} SkippedAttachmentTombstones={SkippedAttachmentTombstones}",
                    skippedTaskDeltas,
                    skippedAttachmentDeltas,
                    skippedTaskTombstones,
                    skippedAttachmentTombstones);
                return;
            }
        }
    }

    private void ApplyTaskDeltas(SQLite.SQLiteConnection sqlConn, IEnumerable<ClientSyncTaskDeltaDto> deltas, ref int skippedTaskDeltas)
    {
        foreach (var delta in deltas)
        {
            if (HasPendingTaskState(sqlConn, delta.TaskId))
            {
                skippedTaskDeltas++;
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

            sqlConn.Execute("DELETE FROM Tombstones WHERE EntityType = ? AND EntityId = ?", SyncEntityTypes.Task, delta.TaskId);
        }
    }

    private void ApplyAttachmentDeltas(SQLite.SQLiteConnection sqlConn, IEnumerable<ClientSyncAttachmentDeltaDto> attachments, ref int skippedAttachmentDeltas)
    {
        foreach (var attachment in attachments)
        {
            if (HasPendingTaskState(sqlConn, attachment.TaskId) || HasPendingAttachmentState(sqlConn, attachment.AttachmentId))
            {
                skippedAttachmentDeltas++;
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

            if (!shouldQueueDownload)
            {
                continue;
            }

            var existingQueue = sqlConn.Table<AttachmentQueueItem>()
                .Where(x => x.AttachmentId == attachment.AttachmentId && x.OperationType == AttachmentQueueOperationTypes.Download && x.Status != AttachmentQueueStatuses.Processed)
                .FirstOrDefault();

            if (existingQueue is null)
            {
                sqlConn.Insert(new AttachmentQueueItem
                {
                    QueueId = Guid.NewGuid(),
                    AttachmentId = attachment.AttachmentId,
                    TaskId = attachment.TaskId,
                    OperationType = AttachmentQueueOperationTypes.Download,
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
                    Status = AttachmentQueueStatuses.Pending,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }
    }

    private static void ApplyTaskTombstones(SQLite.SQLiteConnection sqlConn, IEnumerable<ClientSyncTombstoneDeltaDto> tombstones, ISet<string> filesPendingDelete, ref int skippedTaskTombstones)
    {
        foreach (var tombstone in tombstones)
        {
            if (HasPendingTaskState(sqlConn, tombstone.EntityId))
            {
                skippedTaskTombstones++;
                continue;
            }

            var attachments = sqlConn.Table<TaskAttachment>().Where(x => x.TaskId == tombstone.EntityId).ToList();
            foreach (var attachment in attachments)
            {
                if (!string.IsNullOrWhiteSpace(attachment.StoragePath))
                {
                    filesPendingDelete.Add(attachment.StoragePath);
                }
            }

            sqlConn.Execute("DELETE FROM TaskAttachments WHERE TaskId = ?", tombstone.EntityId);
            sqlConn.Execute("DELETE FROM TaskNotes WHERE TaskId = ?", tombstone.EntityId);
            sqlConn.Execute("DELETE FROM TaskActivityLog WHERE TaskId = ?", tombstone.EntityId);
            sqlConn.Execute("DELETE FROM Tasks WHERE TaskId = ?", tombstone.EntityId);
            sqlConn.Execute("DELETE FROM Outbox WHERE EntityType = ? AND EntityId = ?", SyncEntityTypes.Task, tombstone.EntityId);
            sqlConn.Execute("DELETE FROM Tombstones WHERE EntityType = ? AND EntityId = ?", SyncEntityTypes.Task, tombstone.EntityId);
        }
    }

    private static void ApplyAttachmentTombstones(SQLite.SQLiteConnection sqlConn, IEnumerable<ClientSyncTombstoneDeltaDto> tombstones, ISet<string> filesPendingDelete, ref int skippedAttachmentTombstones)
    {
        foreach (var tombstone in tombstones)
        {
            var existingAttachment = sqlConn.Find<TaskAttachment>(tombstone.EntityId);
            if ((existingAttachment is not null && HasPendingTaskState(sqlConn, existingAttachment.TaskId))
                || HasPendingAttachmentState(sqlConn, tombstone.EntityId))
            {
                skippedAttachmentTombstones++;
                continue;
            }

            if (existingAttachment is not null && !string.IsNullOrWhiteSpace(existingAttachment.StoragePath))
            {
                filesPendingDelete.Add(existingAttachment.StoragePath);
            }

            sqlConn.Execute("DELETE FROM AttachmentQueue WHERE AttachmentId = ?", tombstone.EntityId);
            sqlConn.Execute("DELETE FROM TaskAttachments WHERE AttachmentId = ?", tombstone.EntityId);
            sqlConn.Execute("DELETE FROM Tombstones WHERE EntityType = ? AND EntityId = ?", SyncEntityTypes.Attachment, tombstone.EntityId);
        }
    }

    private string GetAttachmentLocalPath(Guid attachmentId, string fileName)
    {
        var folder = Path.Combine(appDataPathProvider.AppDataDirectory, "task-attachments");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{attachmentId:N}{Path.GetExtension(fileName)}");
    }

    private static bool HasPendingTaskState(SQLite.SQLiteConnection sqlConn, Guid taskId)
    {
        var hasLocalPending = sqlConn.ExecuteScalar<int>(
            "SELECT COUNT(1) FROM Outbox WHERE EntityType = ? AND EntityId = ? AND Status IN (?, ?)",
            SyncEntityTypes.Task,
            taskId,
            OutboxStatuses.Pending,
            OutboxStatuses.Conflict) > 0;
        var hasOpenConflict = sqlConn.ExecuteScalar<int>(
            "SELECT COUNT(1) FROM ConflictInbox WHERE TaskId = ? AND Status = ?",
            taskId,
            ConflictInboxStatuses.Open) > 0;
        return hasLocalPending || hasOpenConflict;
    }

    private static bool HasPendingAttachmentState(SQLite.SQLiteConnection sqlConn, Guid attachmentId)
    {
        return sqlConn.ExecuteScalar<int>(
            "SELECT COUNT(1) FROM AttachmentQueue WHERE AttachmentId = ? AND Status IN (?, ?)",
            attachmentId,
            AttachmentQueueStatuses.Pending,
            AttachmentQueueStatuses.Failed) > 0;
    }

    private static void DeleteFiles(IEnumerable<string> filePaths)
    {
        foreach (var filePath in filePaths)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch
            {
                // Keep pull/apply durable even if local file cleanup needs later intervention.
            }
        }
    }
}
