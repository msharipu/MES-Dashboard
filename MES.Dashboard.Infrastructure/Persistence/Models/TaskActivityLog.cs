using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("TaskActivityLog")]
public sealed class TaskActivityLog
{
    [PrimaryKey]
    public Guid ActivityId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    public string ActionType { get; set; } = string.Empty;
    public string OldValue { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
