namespace MES.SyncApi.Contracts;

public sealed class SyncPullRequestDto
{
    public string? Cursor { get; set; }
    public int? MaxItems { get; set; }
}

public sealed class SyncPullResponseDto
{
    public DateTime ServerTimestampUtc { get; set; } = DateTime.UtcNow;
    public string NextCursor { get; set; } = "0";
    public bool HasMore { get; set; }
    public List<SyncTaskDeltaDto> Tasks { get; set; } = new();
    public List<SyncAttachmentDeltaDto> Attachments { get; set; } = new();
    public List<SyncTombstoneDeltaDto> Tombstones { get; set; } = new();
}

public sealed class SyncTaskDeltaDto
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string ToolId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string ShortRemark { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Team { get; set; } = string.Empty;
    public string Shift { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class SyncTombstoneDeltaDto
{
    public string EntityType { get; set; } = "Task";
    public Guid EntityId { get; set; }
    public DateTime DeletedAt { get; set; }
}

public sealed class SyncAttachmentDeltaDto
{
    public Guid AttachmentId { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
