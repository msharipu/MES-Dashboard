namespace MES.SyncApi.Contracts;

public sealed class SyncPushResponseDto
{
    public Guid BatchId { get; set; }
    public DateTime ServerTimestampUtc { get; set; } = DateTime.UtcNow;
    public List<SyncOperationResultDto> Results { get; set; } = new();
}

public sealed class SyncOperationResultDto
{
    public Guid OperationId { get; set; }
    public string Outcome { get; set; } = string.Empty; // Applied|Conflict|Rejected
    public Guid TaskId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ServerRowVersion { get; set; }
    public string? ResolutionType { get; set; }
    public List<string> ConflictFields { get; set; } = new();
    public TaskPayloadDto? ServerTask { get; set; }
}
