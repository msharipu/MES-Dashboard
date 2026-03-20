namespace MES.Dashboard.Domain.Tasks;

public sealed class Task
{
    private const string DefaultType = "Hold Disposition";
    private const string DefaultCategory = "MES";
    private const string DefaultTeam = "MES";
    private const string DefaultShift = "Day";

    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = TaskWorkflow.Backlog;
    public string Priority { get; set; } = TaskWorkflow.PriorityP2;
    public string Owner { get; set; } = string.Empty;
    public string ToolId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string ShortRemark { get; set; } = string.Empty;
    public string Type { get; set; } = DefaultType;
    public string Category { get; set; } = DefaultCategory;
    public string Team { get; set; } = DefaultTeam;
    public string Shift { get; set; } = DefaultShift;
    public string ServerRowVersion { get; set; } = string.Empty;
    public List<TaskAttachment> Attachments { get; set; } = new();

    public int PriorityRank => Priority switch
    {
        TaskWorkflow.PriorityP0 => 0,
        TaskWorkflow.PriorityP1 => 1,
        TaskWorkflow.PriorityP2 => 2,
        TaskWorkflow.PriorityP3 => 3,
        _ => 9
    };

    public bool IsUnassigned => TaskWorkflow.IsUnassigned(Owner);
    public bool IsCompleted => TaskWorkflow.IsCompleted(Status);

    public bool IsOverdue(DateTime utcNow) =>
        DueDate is not null && DueDate < utcNow && !IsCompleted;

    public void PrepareForSave(DateTime utcNow)
    {
        if (TaskId == Guid.Empty)
        {
            TaskId = Guid.NewGuid();
        }

        Title = RequireText(Title, nameof(Title));
        Status = NormalizeStatus(Status);
        Priority = NormalizePriority(Priority);
        Owner = NormalizeOptionalText(Owner);
        ToolId = NormalizeOptionalText(ToolId);
        LotId = NormalizeOptionalText(LotId);
        ShortRemark = NormalizeOptionalText(ShortRemark);
        Type = NormalizeWithDefault(Type, DefaultType);
        Category = NormalizeWithDefault(Category, DefaultCategory);
        Team = NormalizeWithDefault(Team, DefaultTeam);
        Shift = NormalizeWithDefault(Shift, DefaultShift);

        if (CreatedAt == default)
        {
            CreatedAt = utcNow;
        }

        Attachments ??= new List<TaskAttachment>();
        foreach (var attachment in Attachments)
        {
            attachment.PrepareForSave(TaskId, utcNow);
        }
    }

    public bool MoveToStatus(string status)
    {
        var nextStatus = NormalizeStatus(status);
        if (string.Equals(Status, nextStatus, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Status = nextStatus;
        return true;
    }

    public bool AssignTo(string owner)
    {
        var nextOwner = NormalizeOptionalText(owner);
        if (string.Equals(Owner, nextOwner, StringComparison.Ordinal))
        {
            return false;
        }

        Owner = nextOwner;
        return true;
    }

    public bool ChangePriority(string priority)
    {
        var nextPriority = NormalizePriority(priority);
        if (string.Equals(Priority, nextPriority, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Priority = nextPriority;
        return true;
    }

    public bool SetDueDate(DateTime? dueDate)
    {
        if (DueDate == dueDate)
        {
            return false;
        }

        DueDate = dueDate;
        return true;
    }

    public bool SetShortRemark(string shortRemark)
    {
        var nextRemark = NormalizeOptionalText(shortRemark);
        if (string.Equals(ShortRemark, nextRemark, StringComparison.Ordinal))
        {
            return false;
        }

        ShortRemark = nextRemark;
        return true;
    }

    public bool SetType(string type)
    {
        var nextType = NormalizeWithDefault(type, DefaultType);
        if (string.Equals(Type, nextType, StringComparison.Ordinal))
        {
            return false;
        }

        Type = nextType;
        return true;
    }

    public bool SetCategory(string category)
    {
        var nextCategory = NormalizeWithDefault(category, DefaultCategory);
        if (string.Equals(Category, nextCategory, StringComparison.Ordinal))
        {
            return false;
        }

        Category = nextCategory;
        return true;
    }

    public bool SetTeam(string team)
    {
        var nextTeam = NormalizeWithDefault(team, DefaultTeam);
        if (string.Equals(Team, nextTeam, StringComparison.Ordinal))
        {
            return false;
        }

        Team = nextTeam;
        return true;
    }

    public bool SetShift(string shift)
    {
        var nextShift = NormalizeWithDefault(shift, DefaultShift);
        if (string.Equals(Shift, nextShift, StringComparison.Ordinal))
        {
            return false;
        }

        Shift = nextShift;
        return true;
    }

    public void AddAttachment(TaskAttachment attachment, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        EnsureIdentity(utcNow);
        attachment.PrepareForSave(TaskId, utcNow);

        var existingIndex = Attachments.FindIndex(x => x.AttachmentId == attachment.AttachmentId);
        if (existingIndex >= 0)
        {
            Attachments[existingIndex] = attachment;
            return;
        }

        Attachments.Add(attachment);
    }

    public bool RemoveAttachment(Guid attachmentId)
    {
        var removed = Attachments.RemoveAll(x => x.AttachmentId == attachmentId);
        return removed > 0;
    }

    public void ReplaceAttachments(IEnumerable<TaskAttachment> attachments, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(attachments);
        EnsureIdentity(utcNow);
        Attachments = attachments.Select(attachment =>
        {
            attachment.PrepareForSave(TaskId, utcNow);
            return attachment;
        }).ToList();
    }

    private void EnsureIdentity(DateTime utcNow)
    {
        if (TaskId == Guid.Empty)
        {
            TaskId = Guid.NewGuid();
        }

        if (CreatedAt == default)
        {
            CreatedAt = utcNow;
        }
    }

    private static string NormalizeStatus(string status) =>
        TaskWorkflow.NormalizeStatus(status);

    private static string NormalizePriority(string priority) =>
        TaskWorkflow.NormalizePriority(priority);

    private static string NormalizeWithDefault(string value, string defaultValue)
    {
        var normalized = NormalizeOptionalText(value);
        return string.IsNullOrWhiteSpace(normalized) ? defaultValue : normalized;
    }

    private static string NormalizeOptionalText(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    private static string RequireText(string value, string parameterName)
    {
        var normalized = NormalizeOptionalText(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{parameterName} cannot be empty.", parameterName);
        }

        return normalized;
    }
}
