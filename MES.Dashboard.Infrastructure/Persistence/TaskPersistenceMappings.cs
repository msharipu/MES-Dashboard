using System.Collections.Generic;
using MES.Dashboard.Application.Tasks.Contracts;
using DomainTask = MES.Dashboard.Domain.Tasks.Task;
using DomainTaskActivityLog = MES.Dashboard.Domain.Tasks.TaskActivityLog;
using DomainTaskAttachment = MES.Dashboard.Domain.Tasks.TaskAttachment;
using DomainTaskNote = MES.Dashboard.Domain.Tasks.TaskNote;
using PersistenceConflictInboxItem = MES.Dashboard.Infrastructure.Persistence.Models.ConflictInboxItem;
using PersistenceOutboxItem = MES.Dashboard.Infrastructure.Persistence.Models.OutboxItem;
using PersistenceTaskActivityLog = MES.Dashboard.Infrastructure.Persistence.Models.TaskActivityLog;
using PersistenceTaskAttachment = MES.Dashboard.Infrastructure.Persistence.Models.TaskAttachment;
using PersistenceTaskItem = MES.Dashboard.Infrastructure.Persistence.Models.TaskItem;
using PersistenceTaskNote = MES.Dashboard.Infrastructure.Persistence.Models.TaskNote;

namespace MES.Dashboard.Infrastructure.Persistence;

internal static class TaskPersistenceMappings
{
    public static PersistenceTaskItem ToPersistenceModel(this DomainTask task)
    {
        return new PersistenceTaskItem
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
            ServerRowVersion = task.ServerRowVersion
        };
    }

    public static DomainTask ToDomainModel(this PersistenceTaskItem model, IReadOnlyList<DomainTaskAttachment>? attachments = null)
    {
        return new DomainTask
        {
            TaskId = model.TaskId,
            Title = model.Title,
            Status = model.Status,
            Priority = model.Priority,
            Owner = model.Owner,
            ToolId = model.ToolId,
            LotId = model.LotId,
            CreatedAt = model.CreatedAt,
            DueDate = model.DueDate,
            ShortRemark = model.ShortRemark,
            Type = model.Type,
            Category = model.Category,
            Team = model.Team,
            Shift = model.Shift,
            ServerRowVersion = model.ServerRowVersion,
            Attachments = attachments?.ToList() ?? new List<DomainTaskAttachment>()
        };
    }

    public static PersistenceTaskAttachment ToPersistenceModel(this DomainTaskAttachment attachment)
    {
        return new PersistenceTaskAttachment
        {
            AttachmentId = attachment.AttachmentId,
            TaskId = attachment.TaskId,
            FileName = attachment.FileName,
            StoragePath = attachment.StoragePath,
            ContentType = attachment.MimeType,
            SizeBytes = attachment.SizeBytes,
            ContentHashSha256 = attachment.ContentHashSha256,
            CreatedAt = attachment.CreatedAt,
            LastSyncedAt = attachment.LastSyncedAt,
            ServerUpdatedAt = attachment.ServerUpdatedAt
        };
    }

    public static DomainTaskAttachment ToDomainModel(this PersistenceTaskAttachment attachment)
    {
        return new DomainTaskAttachment
        {
            AttachmentId = attachment.AttachmentId,
            TaskId = attachment.TaskId,
            FileName = attachment.FileName,
            StoragePath = attachment.StoragePath,
            MimeType = attachment.ContentType,
            SizeBytes = attachment.SizeBytes,
            ContentHashSha256 = attachment.ContentHashSha256,
            CreatedAt = attachment.CreatedAt,
            LastSyncedAt = attachment.LastSyncedAt,
            ServerUpdatedAt = attachment.ServerUpdatedAt
        };
    }

    public static PersistenceTaskNote ToPersistenceModel(this DomainTaskNote note)
    {
        return new PersistenceTaskNote
        {
            NoteId = note.NoteId,
            TaskId = note.TaskId,
            Content = note.Content,
            CreatedBy = note.CreatedBy,
            CreatedAt = note.CreatedAt
        };
    }

    public static PersistenceTaskActivityLog ToPersistenceModel(this DomainTaskActivityLog activity)
    {
        return new PersistenceTaskActivityLog
        {
            ActivityId = activity.ActivityId,
            TaskId = activity.TaskId,
            ActionType = activity.ActionType,
            OldValue = activity.OldValue,
            NewValue = activity.NewValue,
            User = activity.User,
            CreatedAt = activity.CreatedAt
        };
    }

    public static DomainTaskActivityLog ToDomainModel(this PersistenceTaskActivityLog activity)
    {
        return new DomainTaskActivityLog
        {
            ActivityId = activity.ActivityId,
            TaskId = activity.TaskId,
            ActionType = activity.ActionType,
            OldValue = activity.OldValue,
            NewValue = activity.NewValue,
            User = activity.User,
            CreatedAt = activity.CreatedAt
        };
    }

    public static PersistenceOutboxItem ToPersistenceModel(this OutboxEntry entry)
    {
        return new PersistenceOutboxItem
        {
            OutboxId = entry.OutboxId,
            EntityType = entry.EntityType,
            EntityId = entry.EntityId,
            OperationType = entry.OperationType,
            PayloadJson = entry.PayloadJson,
            Status = entry.Status,
            RetryCount = entry.RetryCount,
            CreatedAt = entry.CreatedAt,
            ProcessedAt = entry.ProcessedAt
        };
    }

    public static PersistenceConflictInboxItem ToPersistenceModel(this ConflictInboxEntry entry)
    {
        return new PersistenceConflictInboxItem
        {
            ConflictId = entry.ConflictId,
            TaskId = entry.TaskId,
            OutboxId = entry.OutboxId,
            Status = entry.Status,
            OperationType = entry.OperationType,
            Message = entry.Message,
            ConflictFieldsJson = entry.ConflictFieldsJson,
            LocalPayloadJson = entry.LocalPayloadJson,
            ServerPayloadJson = entry.ServerPayloadJson,
            ServerRowVersion = entry.ServerRowVersion,
            Actor = entry.Actor,
            CreatedAt = entry.CreatedAt,
            ResolvedAt = entry.ResolvedAt
        };
    }

    public static ConflictInboxEntry ToContractModel(this PersistenceConflictInboxItem item)
    {
        return new ConflictInboxEntry
        {
            ConflictId = item.ConflictId,
            TaskId = item.TaskId,
            OutboxId = item.OutboxId,
            Status = item.Status,
            OperationType = item.OperationType,
            Message = item.Message,
            ConflictFieldsJson = item.ConflictFieldsJson,
            LocalPayloadJson = item.LocalPayloadJson,
            ServerPayloadJson = item.ServerPayloadJson,
            ServerRowVersion = item.ServerRowVersion,
            Actor = item.Actor,
            CreatedAt = item.CreatedAt,
            ResolvedAt = item.ResolvedAt
        };
    }
}
