using MES.Dashboard.Domain.Tasks;
using MES.Dashboard.Domain.Contexts;
using DashboardTask = MES.Dashboard.Domain.Tasks.Task;

namespace MES.Dashboard.Domain.Tests;

public sealed class TaskDomainBehaviorTests
{
    [Fact]
    public void PrepareForSave_NormalizesDefaultsAndAttachmentIdentity()
    {
        var utcNow = new DateTime(2026, 03, 20, 4, 15, 0, DateTimeKind.Utc);
        var task = new DashboardTask
        {
            Title = "  Disposition lot  ",
            Status = "  InProgress  ",
            Priority = " p1 ",
            Owner = "  MES Eng  ",
            ToolId = "  Tool-01  ",
            LotId = "  Lot-77  ",
            ShortRemark = "  Investigate root cause  ",
            Type = "  ",
            Category = "",
            Team = null!,
            Shift = "  ",
            Attachments =
            [
                new TaskAttachment
                {
                    FileName = "  screenshot.png  ",
                    StoragePath = "  C:/temp/screenshot.png  ",
                    MimeType = " image/png ",
                    ContentHashSha256 = "  abc123  "
                }
            ]
        };

        task.PrepareForSave(utcNow);

        Assert.NotEqual(Guid.Empty, task.TaskId);
        Assert.Equal("Disposition lot", task.Title);
        Assert.Equal("inprogress", task.Status);
        Assert.Equal("P1", task.Priority);
        Assert.Equal("MES Eng", task.Owner);
        Assert.Equal("Tool-01", task.ToolId);
        Assert.Equal("Lot-77", task.LotId);
        Assert.Equal("Investigate root cause", task.ShortRemark);
        Assert.Equal("Hold Disposition", task.Type);
        Assert.Equal("MES", task.Category);
        Assert.Equal("MES", task.Team);
        Assert.Equal("Day", task.Shift);
        Assert.Equal(utcNow, task.CreatedAt);
        Assert.Single(task.Attachments);

        var attachment = task.Attachments[0];
        Assert.NotEqual(Guid.Empty, attachment.AttachmentId);
        Assert.Equal(task.TaskId, attachment.TaskId);
        Assert.Equal("screenshot.png", attachment.FileName);
        Assert.Equal("C:/temp/screenshot.png", attachment.StoragePath);
        Assert.Equal("image/png", attachment.MimeType);
        Assert.Equal("abc123", attachment.ContentHashSha256);
        Assert.Equal(utcNow, attachment.CreatedAt);
    }

    [Fact]
    public void TaskStateHelpers_UseCanonicalWorkflowValues()
    {
        var task = new DashboardTask
        {
            Status = "backlog",
            Priority = "P2"
        };

        Assert.True(task.MoveToStatus(" done "));
        Assert.True(task.IsCompleted);
        Assert.False(task.MoveToStatus("done"));
        Assert.True(task.ChangePriority("p0"));
        Assert.Equal("P0", task.Priority);
        Assert.True(task.AssignTo("  MES Eng  "));
        Assert.Equal("MES Eng", task.Owner);
        Assert.False(task.IsUnassigned);
    }

    [Fact]
    public void AttachmentAndNoteFactories_ValidateAndTrimInput()
    {
        var utcNow = new DateTime(2026, 03, 20, 4, 15, 0, DateTimeKind.Utc);

        var attachment = new TaskAttachment
        {
            FileName = "  report.pdf ",
            StoragePath = "  /tmp/report.pdf ",
            MimeType = " application/pdf "
        };

        attachment.PrepareForSave(Guid.NewGuid(), utcNow);
        Assert.Equal("report.pdf", attachment.FileName);
        Assert.Equal("/tmp/report.pdf", attachment.StoragePath);
        Assert.Equal("application/pdf", attachment.MimeType);

        var note = TaskNote.Create(Guid.NewGuid(), "  Check the lot history  ", "  MES Eng  ", utcNow);
        Assert.Equal("Check the lot history", note.Content);
        Assert.Equal("MES Eng", note.CreatedBy);
        Assert.Equal(utcNow, note.CreatedAt);

        var activity = TaskActivityLog.Create(Guid.NewGuid(), "  StatusChanged  ", " backlog ", " done ", "  MES Eng  ", utcNow);
        Assert.Equal("StatusChanged", activity.ActionType);
        Assert.Equal("backlog", activity.OldValue);
        Assert.Equal("done", activity.NewValue);
        Assert.Equal("MES Eng", activity.User);
        Assert.Equal(utcNow, activity.CreatedAt);
    }

    [Fact]
    public void BoundedContextCatalog_DeclaresTheExpectedContexts()
    {
        Assert.Equal(6, BoundedContexts.All.Count);
        Assert.Contains(BoundedContexts.TaskCollaboration, BoundedContexts.All);
        Assert.Contains(BoundedContexts.Synchronization, BoundedContexts.All);
        Assert.Contains(BoundedContexts.AttachmentTransfer, BoundedContexts.All);
        Assert.Contains(BoundedContexts.OperationalDashboard, BoundedContexts.All);
        Assert.Contains(BoundedContexts.Genealogy, BoundedContexts.All);
        Assert.Contains(BoundedContexts.IdentityAndAccess, BoundedContexts.All);
    }
}
