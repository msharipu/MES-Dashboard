using System.Text.Json;
using MauiApp1.Models;

namespace MauiApp1.Services;

public sealed class OutboxService : IOutboxService
{
    public OutboxItem BuildTaskUpsert(TaskItem task, string operationType, string actor, TaskItem? baseTask = null)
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

        return new OutboxItem
        {
            OutboxId = Guid.NewGuid(),
            EntityType = "Task",
            EntityId = task.TaskId,
            OperationType = operationType,
            PayloadJson = payload,
            Status = "Pending",
            RetryCount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }

    public OutboxItem BuildTaskDelete(Guid taskId, string actor, string? baseRowVersion)
    {
        var payload = JsonSerializer.Serialize(new TaskDeleteOutboxPayloadDto
        {
            TaskId = taskId,
            Actor = actor,
            BaseRowVersion = baseRowVersion,
            UtcTimestamp = DateTime.UtcNow
        });

        return new OutboxItem
        {
            OutboxId = Guid.NewGuid(),
            EntityType = "Task",
            EntityId = taskId,
            OperationType = "Delete",
            PayloadJson = payload,
            Status = "Pending",
            RetryCount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }
}
