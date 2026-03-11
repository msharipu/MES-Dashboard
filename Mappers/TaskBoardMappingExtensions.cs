using MauiApp1.Models;
using DashboardTask = MES.Dashboard.Domain.Tasks.Task;
using DashboardTaskActivityLog = MES.Dashboard.Domain.Tasks.TaskActivityLog;
using DashboardTaskAttachment = MES.Dashboard.Domain.Tasks.TaskAttachment;
using DashboardTaskNote = MES.Dashboard.Domain.Tasks.TaskNote;

namespace MauiApp1.Mappers;

public static class TaskBoardMappingExtensions
{
    public static DashboardTask ToDomainModel(this TaskItem model)
    {
        return new DashboardTask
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
            Attachments = model.Attachments.Select(ToDomainModel).ToList()
        };
    }

    public static TaskItem ToUiModel(this DashboardTask task)
    {
        return new TaskItem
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
            ServerRowVersion = task.ServerRowVersion,
            Attachments = task.Attachments.Select(ToUiModel).ToList()
        };
    }

    public static DashboardTaskAttachment ToDomainModel(this TaskAttachment attachment)
    {
        return new DashboardTaskAttachment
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

    public static TaskAttachment ToUiModel(this DashboardTaskAttachment attachment)
    {
        return new TaskAttachment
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

    public static DashboardTaskNote ToDomainModel(this TaskNote note)
    {
        return new DashboardTaskNote
        {
            NoteId = note.NoteId,
            TaskId = note.TaskId,
            Content = note.Content,
            CreatedBy = note.CreatedBy,
            CreatedAt = note.CreatedAt
        };
    }

    public static TaskNote ToUiModel(this DashboardTaskNote note)
    {
        return new TaskNote
        {
            NoteId = note.NoteId,
            TaskId = note.TaskId,
            Content = note.Content,
            CreatedBy = note.CreatedBy,
            CreatedAt = note.CreatedAt
        };
    }

    public static DashboardTaskActivityLog ToDomainModel(this TaskActivityLog activity)
    {
        return new DashboardTaskActivityLog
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

    public static TaskActivityLog ToUiModel(this DashboardTaskActivityLog activity)
    {
        return new TaskActivityLog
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
}
