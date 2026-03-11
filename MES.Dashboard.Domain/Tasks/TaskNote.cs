namespace MES.Dashboard.Domain.Tasks;

public sealed class TaskNote
{
    public Guid NoteId { get; set; }
    public Guid TaskId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
