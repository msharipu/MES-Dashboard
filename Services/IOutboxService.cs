using MauiApp1.Models;

namespace MauiApp1.Services;

public interface IOutboxService
{
    OutboxItem BuildTaskUpsert(TaskItem task, string operationType, string actor, TaskItem? baseTask = null);
    OutboxItem BuildTaskDelete(Guid taskId, string actor, string? baseRowVersion);
}
