using MauiApp1.Models;
using MauiApp1;

namespace MauiApp1.Repositories;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetAllTasksAsync();
    Task<TaskItem?> GetTaskByIdAsync(Guid id);
    Task CreateTaskAsync(TaskItem task, OutboxItem? outboxItem = null);
    Task UpdateTaskAsync(TaskItem task, OutboxItem? outboxItem = null);
    Task DeleteTaskAsync(Guid id, OutboxItem? outboxItem = null);

    Task<IReadOnlyList<TaskActivityLog>> GetTaskActivityAsync(Guid taskId);
    Task AddActivityAsync(TaskActivityLog activity);

    Task AddTaskNoteAsync(TaskNote note);
    Task AddAttachmentAsync(TaskAttachment attachment);
}

