namespace MES.Dashboard.Domain.Tasks;

public sealed class TaskAttachment
{
    public Guid AttachmentId { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string MimeType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public DateTime? ServerUpdatedAt { get; set; }
}
