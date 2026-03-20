using System.Text.Json;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Application.Tasks.Contracts;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Models;
using Microsoft.Extensions.Logging;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncPushProcessor(
    DatabaseService databaseService,
    SyncFeatureOptions options,
    IConflictInboxService conflictInboxService,
    ISyncApiClient syncApiClient,
    ISyncTelemetryService telemetryService,
    ILogger<SyncPushProcessor> logger) : ISyncPushProcessor
{
    public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var conn = await databaseService.GetConnectionAsync();

        while (true)
        {
            var batchSize = Math.Max(options.PushBatchSize, 1);
            var outboxItems = await conn.Table<OutboxItem>()
                .Where(x => x.Status == OutboxStatuses.Pending)
                .OrderBy(x => x.CreatedAt)
                .Take(batchSize)
                .ToListAsync();

            if (outboxItems.Count == 0)
            {
                logger.LogDebug("Sync push found no pending outbox items.");
                return;
            }

            var byOutbox = outboxItems.ToDictionary(x => x.OutboxId, x => x);
            var request = new ClientSyncPushRequestDto
            {
                BatchId = Guid.NewGuid(),
                ClientId = string.IsNullOrWhiteSpace(options.SyncClientId) ? "maui-client" : options.SyncClientId,
                Changes = outboxItems.Select(MapOutboxToChange).ToList()
            };

            var response = await syncApiClient.PostJsonAsync<ClientSyncPushRequestDto, ClientSyncPushResponseDto>(
                "api/v1/sync/push",
                request,
                cancellationToken);

            logger.LogInformation(
                "Sync push processed batch {BatchId}. Requested={Requested} Applied={Applied} Conflict={Conflicts} Rejected={Rejected}",
                request.BatchId,
                outboxItems.Count,
                response.Results.Count(x => x.Outcome == SyncOperationOutcomes.Applied),
                response.Results.Count(x => x.Outcome == SyncOperationOutcomes.Conflict),
                response.Results.Count(x => x.Outcome == SyncOperationOutcomes.Rejected));

            await conn.RunInTransactionAsync(sqlConn =>
            {
                var byTask = response.Results
                    .Where(x => x.Outcome == SyncOperationOutcomes.Applied && !string.IsNullOrWhiteSpace(x.ServerRowVersion))
                    .ToDictionary(x => x.TaskId, x => x.ServerRowVersion!, EqualityComparer<Guid>.Default);

                foreach (var result in response.Results)
                {
                    if (!byOutbox.TryGetValue(result.OperationId, out var outbox))
                    {
                        continue;
                    }

                    var nextStatus = result.Outcome switch
                    {
                        SyncOperationOutcomes.Applied => OutboxStatuses.Processed,
                        SyncOperationOutcomes.Conflict => OutboxStatuses.Conflict,
                        SyncOperationOutcomes.Rejected => OutboxStatuses.Failed,
                        _ => OutboxStatuses.Failed
                    };

                    sqlConn.Execute(
                        "UPDATE Outbox SET Status = ?, ProcessedAt = ?, RetryCount = ? WHERE OutboxId = ?",
                        nextStatus,
                        DateTime.UtcNow,
                        nextStatus == OutboxStatuses.Processed ? outbox.RetryCount : outbox.RetryCount + 1,
                        outbox.OutboxId);

                    if (nextStatus == OutboxStatuses.Processed)
                    {
                        sqlConn.Execute("DELETE FROM ConflictInbox WHERE TaskId = ?", result.TaskId);
                    }
                }

                foreach (var pair in byTask)
                {
                    sqlConn.Execute("UPDATE Tasks SET ServerRowVersion = ? WHERE TaskId = ?", pair.Value, pair.Key);
                }
            });

            foreach (var result in response.Results.Where(x => x.Outcome == SyncOperationOutcomes.Conflict))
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
                    Status = ConflictInboxStatuses.Open,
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

            if (response.Results.All(x => x.Outcome != SyncOperationOutcomes.Applied))
            {
                return;
            }
        }
    }

    private static ClientTaskChangeDto MapOutboxToChange(OutboxItem item)
    {
        if (item.OperationType.Equals(SyncOperationTypes.Delete, StringComparison.OrdinalIgnoreCase))
        {
            var payload = JsonSerializer.Deserialize<TaskDeleteOutboxPayloadDto>(item.PayloadJson)
                ?? throw new InvalidOperationException($"Invalid outbox payload for delete {item.OutboxId}.");

            return new ClientTaskChangeDto
            {
                OperationId = item.OutboxId,
                OperationType = SyncOperationTypes.Delete,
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
        if (item.OperationType.Equals(SyncOperationTypes.Delete, StringComparison.OrdinalIgnoreCase))
        {
            return JsonSerializer.Deserialize<TaskDeleteOutboxPayloadDto>(item.PayloadJson)?.Actor ?? "Unknown";
        }

        return JsonSerializer.Deserialize<TaskOutboxPayloadDto>(item.PayloadJson)?.Actor ?? "Unknown";
    }
}
