using MauiApp1;
using MauiApp1.Mappers;
using MauiApp1.Models;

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
        task.TaskId = task.TaskId == Guid.Empty ? Guid.NewGuid() : task.TaskId;
        task.CreatedAt = task.CreatedAt == default ? DateTime.UtcNow : task.CreatedAt;
        task.ShortRemark ??= string.Empty;

        foreach (var attachment in task.Attachments)
        {
            attachment.AttachmentId = attachment.AttachmentId == Guid.Empty ? Guid.NewGuid() : attachment.AttachmentId;
            attachment.TaskId = task.TaskId;
            attachment.CreatedAt = attachment.CreatedAt == default ? DateTime.UtcNow : attachment.CreatedAt;
        }

        var domainTask = task.ToDomainModel();
        var outboxItem = outboxService.BuildTaskUpsert(domainTask, "Create", actingUser);
        await taskRepository.CreateTaskAsync(domainTask, outboxItem);
        await activityService.LogTaskCreatedAsync(task.TaskId, actingUser);

        if (!string.IsNullOrWhiteSpace(task.Owner))
        {
            await activityService.LogOwnerChangeAsync(task.TaskId, string.Empty, task.Owner, actingUser);
        }

        if (!string.IsNullOrWhiteSpace(task.ShortRemark))
        {
            await taskRepository.AddTaskNoteAsync(new MES.Dashboard.Domain.Tasks.TaskNote
            {
                NoteId = Guid.NewGuid(),
                TaskId = task.TaskId,
                Content = task.ShortRemark,
                CreatedBy = actingUser,
                CreatedAt = DateTime.UtcNow
            });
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
        var updatedAttachmentNames = updatedTask.Attachments
            .Select(a => a.StoragePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var attachment in updatedTask.Attachments)
        {
            attachment.AttachmentId = attachment.AttachmentId == Guid.Empty ? Guid.NewGuid() : attachment.AttachmentId;
            attachment.TaskId = updatedTask.TaskId;
            attachment.CreatedAt = attachment.CreatedAt == default ? DateTime.UtcNow : attachment.CreatedAt;
        }

        var domainUpdatedTask = updatedTask.ToDomainModel();
        var outboxItem = outboxService.BuildTaskUpsert(domainUpdatedTask, "Update", actingUser, existingTask);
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
                await taskRepository.AddTaskNoteAsync(new MES.Dashboard.Domain.Tasks.TaskNote
                {
                    NoteId = Guid.NewGuid(),
                    TaskId = updatedTask.TaskId,
                    Content = newNote,
                    CreatedBy = actingUser,
                    CreatedAt = DateTime.UtcNow
                });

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
