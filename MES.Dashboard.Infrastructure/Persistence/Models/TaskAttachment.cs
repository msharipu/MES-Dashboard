using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("TaskAttachments")]
public sealed class TaskAttachment
{
    [PrimaryKey]
    public Guid AttachmentId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public DateTime? ServerUpdatedAt { get; set; }
}
