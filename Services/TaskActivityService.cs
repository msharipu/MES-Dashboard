using MauiApp1.Mappers;
using MauiApp1.Models;

namespace MauiApp1.Services;

public sealed class TaskActivityService(ITaskRepository taskRepository)
{
    public Task LogTaskCreatedAsync(Guid taskId, string user) =>
        LogAsync(taskId, "TaskCreated", string.Empty, "Task created", user);

    public Task LogStatusChangeAsync(Guid taskId, string oldValue, string newValue, string user) =>
        LogAsync(taskId, "StatusChanged", oldValue, newValue, user);

    public Task LogOwnerChangeAsync(Guid taskId, string oldValue, string newValue, string user) =>
        LogAsync(taskId, "OwnerChanged", oldValue, newValue, user);

    public Task LogAttachmentAddedAsync(Guid taskId, string fileName, string user) =>
        LogAsync(taskId, "AttachmentAdded", string.Empty, fileName, user);

    public Task LogNoteAddedAsync(Guid taskId, string preview, string user) =>
        LogAsync(taskId, "NoteAdded", string.Empty, preview, user);

    public Task LogTaskUpdatedAsync(Guid taskId, string oldValue, string newValue, string user) =>
        LogAsync(taskId, "TaskUpdated", oldValue, newValue, user);

    public async Task<IReadOnlyList<TaskActivityLog>> GetTaskActivityAsync(Guid taskId)
    {
        var activity = await taskRepository.GetTaskActivityAsync(taskId);
        return activity.Select(x => x.ToUiModel()).ToList();
    }

    private async Task LogAsync(Guid taskId, string actionType, string oldValue, string newValue, string user)
    {
        var item = new MES.Dashboard.Domain.Tasks.TaskActivityLog
        {
            ActivityId = Guid.NewGuid(),
            TaskId = taskId,
            ActionType = actionType,
            OldValue = oldValue,
            NewValue = newValue,
            User = user,
            CreatedAt = DateTime.UtcNow
        };

        await taskRepository.AddActivityAsync(item);
    }
}
