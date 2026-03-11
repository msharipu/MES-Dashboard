using MES.Dashboard.Application.Interfaces.Repositories;
using MES.Dashboard.Application.Tasks.Contracts;
using MES.Dashboard.Infrastructure.Persistence.Models;
using DomainTask = MES.Dashboard.Domain.Tasks.Task;
using DomainTaskActivityLog = MES.Dashboard.Domain.Tasks.TaskActivityLog;
using DomainTaskAttachment = MES.Dashboard.Domain.Tasks.TaskAttachment;
using DomainTaskNote = MES.Dashboard.Domain.Tasks.TaskNote;
using TaskItemModel = MES.Dashboard.Infrastructure.Persistence.Models.TaskItem;
using TaskActivityLogModel = MES.Dashboard.Infrastructure.Persistence.Models.TaskActivityLog;
using TaskAttachmentModel = MES.Dashboard.Infrastructure.Persistence.Models.TaskAttachment;

namespace MES.Dashboard.Infrastructure.Persistence.Repositories;

public sealed class TaskRepository(DatabaseService databaseService) : ITaskRepository
{
    public async System.Threading.Tasks.Task<IReadOnlyList<DomainTask>> GetAllTasksAsync()
    {
        var conn = await databaseService.GetConnectionAsync();
        var tasks = await conn.Table<TaskItemModel>()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var attachments = await conn.Table<TaskAttachmentModel>()
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        var attachmentsByTask = attachments.GroupBy(a => a.TaskId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<DomainTaskAttachment>)g.Select(x => x.ToDomainModel()).ToList());

        return tasks.Select(task => task.ToDomainModel(attachmentsByTask.GetValueOrDefault(task.TaskId))).ToList();
    }

    public async System.Threading.Tasks.Task<DomainTask?> GetTaskByIdAsync(Guid id)
    {
        var conn = await databaseService.GetConnectionAsync();
        var task = await conn.FindAsync<TaskItemModel>(id);
        if (task is null)
        {
            return null;
        }

        var attachments = await conn.Table<TaskAttachmentModel>()
            .Where(a => a.TaskId == id)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return task.ToDomainModel(attachments.Select(x => x.ToDomainModel()).ToList());
    }

    public async System.Threading.Tasks.Task CreateTaskAsync(DomainTask task, OutboxEntry? outboxEntry = null)
    {
        var persistenceTask = task.ToPersistenceModel();
        var persistenceOutbox = outboxEntry?.ToPersistenceModel();
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Insert(persistenceTask);

            foreach (var attachment in task.Attachments)
            {
                var persistenceAttachment = attachment.ToPersistenceModel();
                persistenceAttachment.AttachmentId = persistenceAttachment.AttachmentId == Guid.Empty ? Guid.NewGuid() : persistenceAttachment.AttachmentId;
                persistenceAttachment.TaskId = persistenceTask.TaskId;
                persistenceAttachment.CreatedAt = persistenceAttachment.CreatedAt == default ? DateTime.UtcNow : persistenceAttachment.CreatedAt;
                sqlConn.Insert(persistenceAttachment);
            }

            if (persistenceOutbox is not null)
            {
                sqlConn.Insert(persistenceOutbox);
            }
        });
    }

    public async System.Threading.Tasks.Task UpdateTaskAsync(DomainTask task, OutboxEntry? outboxEntry = null)
    {
        var persistenceTask = task.ToPersistenceModel();
        var persistenceOutbox = outboxEntry?.ToPersistenceModel();
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Update(persistenceTask);
            sqlConn.Execute("DELETE FROM TaskAttachments WHERE TaskId = ?", persistenceTask.TaskId);

            foreach (var attachment in task.Attachments)
            {
                var persistenceAttachment = attachment.ToPersistenceModel();
                persistenceAttachment.AttachmentId = persistenceAttachment.AttachmentId == Guid.Empty ? Guid.NewGuid() : persistenceAttachment.AttachmentId;
                persistenceAttachment.TaskId = persistenceTask.TaskId;
                persistenceAttachment.CreatedAt = persistenceAttachment.CreatedAt == default ? DateTime.UtcNow : persistenceAttachment.CreatedAt;
                sqlConn.Insert(persistenceAttachment);
            }

            if (persistenceOutbox is not null)
            {
                sqlConn.Insert(persistenceOutbox);
            }
        });
    }

    public async System.Threading.Tasks.Task DeleteTaskAsync(Guid id, OutboxEntry? outboxEntry = null)
    {
        var persistenceOutbox = outboxEntry?.ToPersistenceModel();
        var conn = await databaseService.GetConnectionAsync();
        var attachments = await conn.Table<TaskAttachmentModel>().Where(x => x.TaskId == id).ToListAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Execute("DELETE FROM TaskAttachments WHERE TaskId = ?", id);
            sqlConn.Execute("DELETE FROM TaskNotes WHERE TaskId = ?", id);
            sqlConn.Execute("DELETE FROM TaskActivityLog WHERE TaskId = ?", id);
            sqlConn.Delete<TaskItemModel>(id);
            sqlConn.Insert(new Tombstone
            {
                TombstoneId = Guid.NewGuid(),
                EntityType = "Task",
                EntityId = id,
                DeletedAt = DateTime.UtcNow
            });

            if (persistenceOutbox is not null)
            {
                sqlConn.Insert(persistenceOutbox);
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

    public async System.Threading.Tasks.Task<IReadOnlyList<DomainTaskActivityLog>> GetTaskActivityAsync(Guid taskId)
    {
        var conn = await databaseService.GetConnectionAsync();
        var activities = await conn.Table<TaskActivityLogModel>()
            .Where(a => a.TaskId == taskId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        return activities.Select(x => x.ToDomainModel()).ToList();
    }

    public async System.Threading.Tasks.Task AddActivityAsync(DomainTaskActivityLog activity)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.InsertAsync(activity.ToPersistenceModel());
    }

    public async System.Threading.Tasks.Task AddTaskNoteAsync(DomainTaskNote note)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.InsertAsync(note.ToPersistenceModel());
    }

    public async System.Threading.Tasks.Task AddAttachmentAsync(DomainTaskAttachment attachment)
    {
        var conn = await databaseService.GetConnectionAsync();
        await conn.InsertAsync(attachment.ToPersistenceModel());
    }
}
