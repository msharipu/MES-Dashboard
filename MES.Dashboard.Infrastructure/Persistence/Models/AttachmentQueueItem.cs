using MES.Dashboard.Application.Sync.Contracts;
using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("AttachmentQueue")]
public sealed class AttachmentQueueItem
{
    [PrimaryKey]
    public Guid QueueId { get; set; }

    [Indexed]
    public Guid AttachmentId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    public string OperationType { get; set; } = string.Empty;
    public string LocalPath { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public long BytesTransferred { get; set; }
    public string HashSha256 { get; set; } = string.Empty;
    public string Status { get; set; } = AttachmentQueueStatuses.Pending;
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
