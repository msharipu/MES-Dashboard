using SQLite;

namespace MauiApp1.Models;

[Table("AttachmentQueue")]
public sealed class AttachmentQueueItem
{
    [PrimaryKey]
    public Guid QueueId { get; set; }

    [Indexed]
    public Guid AttachmentId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    [NotNull]
    public string OperationType { get; set; } = "Upload";

    public string LocalPath { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public long BytesTransferred { get; set; }
    public string? LastError { get; set; }

    [Indexed]
    public string Status { get; set; } = "Pending";

    public int RetryCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
