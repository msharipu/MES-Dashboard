using SQLite;

namespace MauiApp1.Models;

[Table("TaskNotes")]
public sealed class TaskNote
{
    [PrimaryKey]
    public Guid NoteId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    [NotNull]
    public string Content { get; set; } = string.Empty;

    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

