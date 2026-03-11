using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("TaskNotes")]
public sealed class TaskNote
{
    [PrimaryKey]
    public Guid NoteId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    public string Content { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
