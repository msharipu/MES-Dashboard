using MauiApp1;
using MauiApp1.Mappers;
using MauiApp1.Models;
using MES.Dashboard.Application.Sync.Contracts;

namespace MauiApp1.Services;

public sealed class TaskService(
    ITaskRepository taskRepository,
    TaskActivityService activityService,
    IOutboxService outboxService,
    IAttachmentSyncService attachmentSyncService)
{
    public async Task<IReadOnlyList<TaskItem>> GetAllTasksAsync()
    {
        var tasks = await taskRepository.GetAllTasksAsync();
        return tasks.Select(x => x.ToUiModel()).ToList();
    }

    public async Task<TaskItem?> GetTaskByIdAsync(Guid taskId)
    {
        var task = await taskRepository.GetTaskByIdAsync(taskId);
        return task?.ToUiModel();
    }

    public async Task<TaskItem> CreateTaskAsync(TaskItem task, string actingUser)
    {
        var domainTask = task.ToDomainModel();
        var utcNow = DateTime.UtcNow;
        domainTask.PrepareForSave(utcNow);
        task = domainTask.ToUiModel();

        var outboxItem = outboxService.BuildTaskUpsert(domainTask, SyncOperationTypes.Create, actingUser);
        await taskRepository.CreateTaskAsync(domainTask, outboxItem);
        await activityService.LogTaskCreatedAsync(task.TaskId, actingUser);

        if (!string.IsNullOrWhiteSpace(task.Owner))
        {
            await activityService.LogOwnerChangeAsync(task.TaskId, string.Empty, task.Owner, actingUser);
        }

        if (!string.IsNullOrWhiteSpace(task.ShortRemark))
        {
            var note = MES.Dashboard.Domain.Tasks.TaskNote.Create(task.TaskId, task.ShortRemark, actingUser, utcNow);
            await taskRepository.AddTaskNoteAsync(note);
            await activityService.LogNoteAddedAsync(task.TaskId, BuildPreview(task.ShortRemark), actingUser);
        }

        foreach (var attachment in task.Attachments)
        {
            await activityService.LogAttachmentAddedAsync(task.TaskId, attachment.FileName, actingUser);
            await attachmentSyncService.QueueAttachmentUploadAsync(attachment.ToDomainModel());
        }

        return task;
    }

    public async Task UpdateTaskAsync(TaskItem updatedTask, string actingUser)
    {
        var existingTask = await taskRepository.GetTaskByIdAsync(updatedTask.TaskId);
        if (existingTask is null)
        {
            throw new InvalidOperationException($"Task {updatedTask.TaskId} not found.");
        }

        var existingUiTask = existingTask.ToUiModel();
        var existingAttachmentNames = existingUiTask.Attachments
            .Select(a => a.StoragePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var domainUpdatedTask = updatedTask.ToDomainModel();
        var utcNow = DateTime.UtcNow;
        domainUpdatedTask.PrepareForSave(utcNow);
        updatedTask = domainUpdatedTask.ToUiModel();
        var updatedAttachmentNames = updatedTask.Attachments
            .Select(a => a.StoragePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var outboxItem = outboxService.BuildTaskUpsert(domainUpdatedTask, SyncOperationTypes.Update, actingUser, existingTask);
        await taskRepository.UpdateTaskAsync(domainUpdatedTask, outboxItem);

        if (!string.Equals(existingUiTask.Status, updatedTask.Status, StringComparison.OrdinalIgnoreCase))
        {
            await activityService.LogStatusChangeAsync(updatedTask.TaskId, existingUiTask.Status, updatedTask.Status, actingUser);
        }

        if (!string.Equals(existingUiTask.Owner, updatedTask.Owner, StringComparison.OrdinalIgnoreCase))
        {
            await activityService.LogOwnerChangeAsync(updatedTask.TaskId, existingUiTask.Owner, updatedTask.Owner, actingUser);
        }

        var oldNote = existingUiTask.ShortRemark?.Trim() ?? string.Empty;
        var newNote = updatedTask.ShortRemark?.Trim() ?? string.Empty;
        if (!string.Equals(oldNote, newNote, StringComparison.Ordinal))
        {
            await activityService.LogTaskUpdatedAsync(updatedTask.TaskId, oldNote, newNote, actingUser);
            if (!string.IsNullOrWhiteSpace(newNote))
            {
                var note = MES.Dashboard.Domain.Tasks.TaskNote.Create(updatedTask.TaskId, newNote, actingUser, utcNow);
                await taskRepository.AddTaskNoteAsync(note);

                await activityService.LogNoteAddedAsync(updatedTask.TaskId, BuildPreview(newNote), actingUser);
            }
        }

        foreach (var attachment in updatedTask.Attachments)
        {
            if (!existingAttachmentNames.Contains(attachment.StoragePath))
            {
                await activityService.LogAttachmentAddedAsync(updatedTask.TaskId, attachment.FileName, actingUser);
                await attachmentSyncService.QueueAttachmentUploadAsync(attachment.ToDomainModel());
            }
        }

        foreach (var removedAttachment in existingUiTask.Attachments.Where(a => !updatedAttachmentNames.Contains(a.StoragePath)))
        {
            if (!string.IsNullOrWhiteSpace(removedAttachment.StoragePath) && File.Exists(removedAttachment.StoragePath))
            {
                File.Delete(removedAttachment.StoragePath);
            }
        }
    }

    public async Task DeleteTaskAsync(Guid taskId, string actingUser = "System")
    {
        var existingTask = await taskRepository.GetTaskByIdAsync(taskId);
        var outboxItem = outboxService.BuildTaskDelete(taskId, actingUser, existingTask?.ServerRowVersion);
        await taskRepository.DeleteTaskAsync(taskId, outboxItem);
    }

    public async Task<IReadOnlyList<TaskActivityLog>> GetTaskActivityAsync(Guid taskId)
    {
        return await activityService.GetTaskActivityAsync(taskId);
    }

    private static string BuildPreview(string input)
    {
        const int maxLength = 80;
        var text = input.Trim();
        if (text.Length <= maxLength)
        {
            return text;
        }

        return text[..maxLength] + "...";
    }
}
