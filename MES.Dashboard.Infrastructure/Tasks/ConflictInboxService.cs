using System.Text.Json;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Application.Tasks.Contracts;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Models;
using DomainTask = MES.Dashboard.Domain.Tasks.Task;
using TaskItemModel = MES.Dashboard.Infrastructure.Persistence.Models.TaskItem;

namespace MES.Dashboard.Infrastructure.Tasks;

public sealed class ConflictInboxService(DatabaseService databaseService, IOutboxService outboxService) : IConflictInboxService
{
    public async System.Threading.Tasks.Task<IReadOnlyList<ConflictInboxEntry>> GetOpenConflictsAsync()
    {
        var conn = await databaseService.GetConnectionAsync();
        var conflicts = await conn.Table<ConflictInboxItem>()
            .Where(x => x.Status == ConflictInboxStatuses.Open)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        return conflicts.Select(x => x.ToContractModel()).ToList();
    }

    public async System.Threading.Tasks.Task StoreConflictAsync(ConflictInboxEntry conflict)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Execute("DELETE FROM ConflictInbox WHERE TaskId = ? AND Status = ?", conflict.TaskId, ConflictInboxStatuses.Open);
            sqlConn.Insert(conflict.ToPersistenceModel());
        });
    }

    public async System.Threading.Tasks.Task ResolveKeepMineAsync(Guid conflictId)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            var conflict = sqlConn.Find<ConflictInboxItem>(conflictId)
                ?? throw new InvalidOperationException($"Conflict {conflictId} not found.");

            var task = sqlConn.Find<TaskItemModel>(conflict.TaskId)
                ?? throw new InvalidOperationException($"Task {conflict.TaskId} not found.");

            var serverTask = string.IsNullOrWhiteSpace(conflict.ServerPayloadJson)
                ? null
                : JsonSerializer.Deserialize<ClientTaskPayloadDto>(conflict.ServerPayloadJson);

            task.ServerRowVersion = conflict.ServerRowVersion ?? string.Empty;
            sqlConn.Update(task);

            sqlConn.Execute("DELETE FROM Outbox WHERE EntityType = ? AND EntityId = ?", SyncEntityTypes.Task, task.TaskId);
            sqlConn.Insert(outboxService.BuildTaskUpsert(
                task.ToDomainModel(),
                SyncOperationTypes.Update,
                string.IsNullOrWhiteSpace(conflict.Actor) ? "Conflict Resolver" : conflict.Actor,
                serverTask is null ? null : MapTask(serverTask, task.TaskId, conflict.ServerRowVersion)).ToPersistenceModel());

            conflict.Status = ConflictInboxStatuses.ResolvedKeepMine;
            conflict.ResolvedAt = DateTime.UtcNow;
            sqlConn.Update(conflict);
        });
    }

    public async System.Threading.Tasks.Task ResolveAcceptServerAsync(Guid conflictId)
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

                var existing = sqlConn.Find<TaskItemModel>(conflict.TaskId);
                if (existing is null)
                {
                    sqlConn.Insert(MapTask(payload, conflict.TaskId, conflict.ServerRowVersion).ToPersistenceModel());
                }
                else
                {
                    ApplyTask(existing, payload, conflict.ServerRowVersion);
                    sqlConn.Update(existing);
                }
            }

            sqlConn.Execute("DELETE FROM Outbox WHERE EntityType = ? AND EntityId = ?", SyncEntityTypes.Task, conflict.TaskId);

            conflict.Status = ConflictInboxStatuses.ResolvedAcceptServer;
            conflict.ResolvedAt = DateTime.UtcNow;
            sqlConn.Update(conflict);
        });
    }

    private static DomainTask MapTask(ClientTaskPayloadDto payload, Guid taskId, string? rowVersion)
    {
        return new DomainTask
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

    private static void ApplyTask(TaskItemModel task, ClientTaskPayloadDto payload, string? rowVersion)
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
