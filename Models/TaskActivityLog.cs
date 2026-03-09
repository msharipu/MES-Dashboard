using SQLite;

namespace MauiApp1.Models;

[Table("TaskActivityLog")]
public sealed class TaskActivityLog
{
    [PrimaryKey]
    public Guid ActivityId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    [NotNull]
    public string ActionType { get; set; } = string.Empty;

    public string OldValue { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

