using System.Text.Json;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Application.Tasks.Contracts;
using DashboardTask = MES.Dashboard.Domain.Tasks.Task;

namespace MES.Dashboard.Infrastructure.Tasks;

public sealed class OutboxService : IOutboxService
{
    public OutboxEntry BuildTaskUpsert(DashboardTask task, string operationType, string actor, DashboardTask? baseTask = null)
    {
        var payload = JsonSerializer.Serialize(new TaskOutboxPayloadDto
        {
            TaskId = task.TaskId,
            Title = task.Title,
            Status = task.Status,
            Priority = task.Priority,
            Owner = task.Owner,
            ToolId = task.ToolId,
            LotId = task.LotId,
            CreatedAt = task.CreatedAt,
            DueDate = task.DueDate,
            ShortRemark = task.ShortRemark,
            Type = task.Type,
            Category = task.Category,
            Team = task.Team,
            Shift = task.Shift,
            Actor = actor,
            BaseRowVersion = task.ServerRowVersion,
            UtcTimestamp = DateTime.UtcNow,
            BaseTask = baseTask is null ? null : new ClientTaskPayloadDto
            {
                Title = baseTask.Title,
                Status = baseTask.Status,
                Priority = baseTask.Priority,
                Owner = baseTask.Owner,
                ToolId = baseTask.ToolId,
                LotId = baseTask.LotId,
                CreatedAt = baseTask.CreatedAt,
                DueDate = baseTask.DueDate,
                ShortRemark = baseTask.ShortRemark,
                Type = baseTask.Type,
                Category = baseTask.Category,
                Team = baseTask.Team,
                Shift = baseTask.Shift
            }
        });

        return new OutboxEntry
        {
            OutboxId = Guid.NewGuid(),
            EntityType = SyncEntityTypes.Task,
            EntityId = task.TaskId,
            OperationType = operationType,
            PayloadJson = payload,
            Status = OutboxStatuses.Pending,
            RetryCount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }

    public OutboxEntry BuildTaskDelete(Guid taskId, string actor, string? baseRowVersion)
    {
        var payload = JsonSerializer.Serialize(new TaskDeleteOutboxPayloadDto
        {
            TaskId = taskId,
            Actor = actor,
            BaseRowVersion = baseRowVersion,
            UtcTimestamp = DateTime.UtcNow
        });

        return new OutboxEntry
        {
            OutboxId = Guid.NewGuid(),
            EntityType = SyncEntityTypes.Task,
            EntityId = taskId,
            OperationType = SyncOperationTypes.Delete,
            PayloadJson = payload,
            Status = OutboxStatuses.Pending,
            RetryCount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }
}
