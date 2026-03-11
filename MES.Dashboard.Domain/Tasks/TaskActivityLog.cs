namespace MES.Dashboard.Domain.Tasks;

public sealed class TaskActivityLog
{
    public Guid ActivityId { get; set; }
    public Guid TaskId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string OldValue { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
