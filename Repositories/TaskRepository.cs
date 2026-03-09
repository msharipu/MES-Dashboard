using MauiApp1.Models;
using MauiApp1.Services;
using MauiApp1;

namespace MauiApp1.Repositories;

public sealed class TaskRepository(DatabaseService databaseService) : ITaskRepository
{
    public async Task<IReadOnlyList<TaskItem>> GetAllTasksAsync()
    {
        var conn = await databaseService.GetConnectionAsync();
        var tasks = await conn.Table<TaskItem>()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        foreach (var task in tasks)
        {
            task.Attachments = await conn.Table<TaskAttachment>()
                .Where(a => a.TaskId == task.TaskId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        return tasks;
    }

    public async Task<TaskItem?> GetTaskByIdAsync(Guid id)
    {
        var conn = await databaseService.GetConnectionAsync();
        var task = await conn.FindAsync<TaskItem>(id);
        if (task is null)
        {
            return null;
        }

        task.Attachments = await conn.Table<TaskAttachment>()
            .Where(a => a.TaskId == id)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return task;
    }

    public async Task CreateTaskAsync(TaskItem task, OutboxItem? outboxItem = null)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Insert(task);

            foreach (var attachment in task.Attachments)
            {
                attachment.AttachmentId = attachment.AttachmentId == Guid.Empty ? Guid.NewGuid() : attachment.AttachmentId;
                attachment.TaskId = task.TaskId;
                attachment.CreatedAt = attachment.CreatedAt == default ? DateTime.UtcNow : attachment.CreatedAt;
                sqlConn.Insert(attachment);
            }

            if (outboxItem is not null)
            {
                sqlConn.Insert(outboxItem);
            }
        });
    }

    public async Task UpdateTaskAsync(TaskItem task, OutboxItem? outboxItem = null)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Update(task);

            sqlConn.Execute("DELETE FROM TaskAttachments WHERE TaskId = ?", task.TaskId);
            foreach (var attachment in task.Attachments)
            {
                attachment.AttachmentId = attachment.AttachmentId == Guid.Empty ? Guid.NewGuid() : attachment.AttachmentId;
                attachment.TaskId = task.TaskId;
                attachment.CreatedAt = attachment.CreatedAt == default ? DateTime.UtcNow : attachment.CreatedAt;
                sqlConn.Insert(attachment);
            }

            if (outboxItem is not null)
            {
                sqlConn.Insert(outboxItem);
            }
        });
    }

    public async Task DeleteTaskAsync(Guid id, OutboxItem? outboxItem = null)
    {
        var conn = await databaseService.GetConnectionAsync();
        var attachments = await conn.Table<TaskAttachment>().Where(x => x.TaskId == id).ToListAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Execute("DELETE FROM TaskAttachments WHERE TaskId = ?", id);
            sqlConn.Execute("DELETE FROM TaskNotes WHERE TaskId = ?", id);
            sqlConn.Execute("DELETE FROM TaskActivityLog WHERE TaskId = ?", id);
            sqlConn.Delete<TaskItem>(id);

            sqlConn.Insert(new Tombstone
            {
                TombstoneId = Guid.NewGuid(),
                EntityType = "Task",
                EntityId = id,
                DeletedAt = DateTime.UtcNow
            });

            if (outboxItem is not null)
            {
                sqlConn.Insert(outboxItem);
            }
        });

        foreach (var attachment in attachments)
        {
            if (!string.IsNullOrWhiteSpace(attachment.StoragePath) && File.Exists(attachment.StoragePath))
            {
                File.Delete(attachment.StoragePath);
            }
        }
    }

    public async Task<IReadOnlyList<TaskActivityLog>> GetTaskActivityAsync(Guid taskId)
    {
        var conn = await databaseService.GetConnectionAsync();
        return await conn.Table<TaskActivityLog>()
            .Where(a => a.TaskId == taskId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task AddActivityAsync(TaskActivityLog activity)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.InsertAsync(activity);
    }

    public async Task AddTaskNoteAsync(TaskNote note)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.InsertAsync(note);
    }

    public async Task AddAttachmentAsync(TaskAttachment attachment)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.InsertAsync(attachment);
    }
}

