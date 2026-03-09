using System.Text.Json;
using MauiApp1.Models;

namespace MauiApp1.Services;

public sealed class ConflictInboxService(DatabaseService databaseService, IOutboxService outboxService) : IConflictInboxService
{
    public async Task<IReadOnlyList<ConflictInboxItem>> GetOpenConflictsAsync()
    {
        var conn = await databaseService.GetConnectionAsync();
        return await conn.Table<ConflictInboxItem>()
            .Where(x => x.Status == "Open")
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task StoreConflictAsync(ConflictInboxItem conflict)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Execute("DELETE FROM ConflictInbox WHERE TaskId = ? AND Status = 'Open'", conflict.TaskId);
            sqlConn.Insert(conflict);
        });
    }

    public async Task ResolveKeepMineAsync(Guid conflictId)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            var conflict = sqlConn.Find<ConflictInboxItem>(conflictId)
                ?? throw new InvalidOperationException($"Conflict {conflictId} not found.");

            var task = sqlConn.Find<TaskItem>(conflict.TaskId)
                ?? throw new InvalidOperationException($"Task {conflict.TaskId} not found.");

            var serverTask = string.IsNullOrWhiteSpace(conflict.ServerPayloadJson)
                ? null
                : JsonSerializer.Deserialize<ClientTaskPayloadDto>(conflict.ServerPayloadJson);

            task.ServerRowVersion = conflict.ServerRowVersion ?? string.Empty;
            sqlConn.Update(task);

            sqlConn.Execute("DELETE FROM Outbox WHERE EntityType = 'Task' AND EntityId = ?", task.TaskId);
            sqlConn.Insert(outboxService.BuildTaskUpsert(
                task,
                "Update",
                string.IsNullOrWhiteSpace(conflict.Actor) ? "Conflict Resolver" : conflict.Actor,
                serverTask is null ? null : MapTask(serverTask, task.TaskId, conflict.ServerRowVersion)));

            conflict.Status = "ResolvedKeepMine";
            conflict.ResolvedAt = DateTime.UtcNow;
            sqlConn.Update(conflict);
        });
    }

    public async Task ResolveAcceptServerAsync(Guid conflictId)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            var conflict = sqlConn.Find<ConflictInboxItem>(conflictId)
                ?? throw new InvalidOperationException($"Conflict {conflictId} not found.");

            if (!string.IsNullOrWhiteSpace(conflict.ServerPayloadJson))
            {
                var payload = JsonSerializer.Deserialize<ClientTaskPayloadDto>(conflict.ServerPayloadJson)
                    ?? throw new InvalidOperationException("Invalid server payload in conflict inbox.");

                var existing = sqlConn.Find<TaskItem>(conflict.TaskId);
                if (existing is null)
                {
                    sqlConn.Insert(MapTask(payload, conflict.TaskId, conflict.ServerRowVersion));
                }
                else
                {
                    ApplyTask(existing, payload, conflict.ServerRowVersion);
                    sqlConn.Update(existing);
                }
            }

            sqlConn.Execute("DELETE FROM Outbox WHERE EntityType = 'Task' AND EntityId = ?", conflict.TaskId);

            conflict.Status = "ResolvedAcceptServer";
            conflict.ResolvedAt = DateTime.UtcNow;
            sqlConn.Update(conflict);
        });
    }

    private static TaskItem MapTask(ClientTaskPayloadDto payload, Guid taskId, string? rowVersion)
    {
        return new TaskItem
        {
            TaskId = taskId,
            Title = payload.Title,
            Status = payload.Status,
            Priority = payload.Priority,
            Owner = payload.Owner,
            ToolId = payload.ToolId,
            LotId = payload.LotId,
            CreatedAt = payload.CreatedAt,
            DueDate = payload.DueDate,
            ShortRemark = payload.ShortRemark,
            Type = payload.Type,
            Category = payload.Category,
            Team = payload.Team,
            Shift = payload.Shift,
            ServerRowVersion = rowVersion ?? string.Empty
        };
    }

    private static void ApplyTask(TaskItem task, ClientTaskPayloadDto payload, string? rowVersion)
    {
        task.Title = payload.Title;
        task.Status = payload.Status;
        task.Priority = payload.Priority;
        task.Owner = payload.Owner;
        task.ToolId = payload.ToolId;
        task.LotId = payload.LotId;
        task.CreatedAt = payload.CreatedAt;
        task.DueDate = payload.DueDate;
        task.ShortRemark = payload.ShortRemark;
        task.Type = payload.Type;
        task.Category = payload.Category;
        task.Team = payload.Team;
        task.Shift = payload.Shift;
        task.ServerRowVersion = rowVersion ?? string.Empty;
    }
}
