namespace MES.Dashboard.Application.Sync.Contracts;

public sealed class ClientSyncPushRequestDto
{
    public Guid BatchId { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public List<ClientTaskChangeDto> Changes { get; set; } = new();
}

public sealed class ClientTaskChangeDto
{
    public Guid OperationId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public Guid TaskId { get; set; }
    public string? BaseRowVersion { get; set; }
    public string Actor { get; set; } = string.Empty;
    public DateTime ClientTimestampUtc { get; set; }
    public ClientTaskPayloadDto? Task { get; set; }
    public ClientTaskPayloadDto? BaseTask { get; set; }
}

public sealed class ClientTaskPayloadDto
{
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
}

public sealed class ClientSyncPushResponseDto
{
    public Guid BatchId { get; set; }
    public DateTime ServerTimestampUtc { get; set; }
    public List<ClientSyncOperationResultDto> Results { get; set; } = new();
}

public sealed class ClientSyncOperationResultDto
{
    public Guid OperationId { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public Guid TaskId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ServerRowVersion { get; set; }
    public string? ResolutionType { get; set; }
    public List<string> ConflictFields { get; set; } = new();
    public ClientTaskPayloadDto? ServerTask { get; set; }
}

public sealed class ClientSyncPullRequestDto
{
    public string? Cursor { get; set; }
    public int? MaxItems { get; set; }
}

public sealed class ClientSyncPullResponseDto
{
    public DateTime ServerTimestampUtc { get; set; }
    public string NextCursor { get; set; } = "0";
    public bool HasMore { get; set; }
    public List<ClientSyncTaskDeltaDto> Tasks { get; set; } = new();
    public List<ClientSyncAttachmentDeltaDto> Attachments { get; set; } = new();
    public List<ClientSyncTombstoneDeltaDto> Tombstones { get; set; } = new();
}

public sealed class ClientSyncTaskDeltaDto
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

public sealed class ClientSyncTombstoneDeltaDto
{
    public string EntityType { get; set; } = "Task";
    public Guid EntityId { get; set; }
    public DateTime DeletedAt { get; set; }
}

public sealed class ClientSyncAttachmentDeltaDto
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

public sealed class TaskOutboxPayloadDto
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
    public string Actor { get; set; } = string.Empty;
    public string? BaseRowVersion { get; set; }
    public DateTime UtcTimestamp { get; set; }
    public ClientTaskPayloadDto? BaseTask { get; set; }
}

public sealed class TaskDeleteOutboxPayloadDto
{
    public Guid TaskId { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string? BaseRowVersion { get; set; }
    public DateTime UtcTimestamp { get; set; }
}

public sealed class AttachmentQueuePayloadDto
{
    public Guid AttachmentId { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public string LocalPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class AttachmentRegisterRequestDto
{
    public Guid AttachmentId { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class AttachmentRegisterResponseDto
{
    public Guid AttachmentId { get; set; }
    public bool IsComplete { get; set; }
    public long UploadedBytes { get; set; }
    public bool BlobAlreadyExists { get; set; }
    public DateTime ServerUpdatedAt { get; set; }
}

public sealed class AttachmentChunkUploadResponseDto
{
    public Guid AttachmentId { get; set; }
    public long UploadedBytes { get; set; }
    public bool IsComplete { get; set; }
    public DateTime? ServerUpdatedAt { get; set; }
}

public sealed class SyncTelemetrySnapshot
{
    public int PendingOutboxCount { get; set; }
    public int PendingAttachmentCount { get; set; }
    public int OpenConflictCount { get; set; }
    public long TotalRuns { get; set; }
    public long SuccessfulRuns { get; set; }
    public long FailedRuns { get; set; }
    public long ConflictCount { get; set; }
    public long ShortCircuits { get; set; }
    public bool CircuitOpen { get; set; }
    public DateTime? CircuitOpenedUntilUtc { get; set; }
    public double LastRunDurationMs { get; set; }
    public double LastPushDurationMs { get; set; }
    public double LastPullDurationMs { get; set; }
    public double LastHttpLatencyMs { get; set; }
    public DateTime? LastSuccessfulRunUtc { get; set; }
    public DateTime? LastSuccessfulPushUtc { get; set; }
    public DateTime? LastSuccessfulPullUtc { get; set; }
    public DateTime? LastFailedRunUtc { get; set; }
    public int SkippedTaskDeltaCount { get; set; }
    public int SkippedAttachmentDeltaCount { get; set; }
    public int SkippedTaskTombstoneCount { get; set; }
    public int SkippedAttachmentTombstoneCount { get; set; }
    public string? LastErrorSummary { get; set; }
}

