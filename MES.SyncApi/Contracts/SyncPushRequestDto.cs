namespace MES.SyncApi.Contracts;

public sealed class SyncPushRequestDto
{
    public Guid BatchId { get; set; } = Guid.NewGuid();
    public string ClientId { get; set; } = string.Empty;
    public List<TaskChangeDto> Changes { get; set; } = new();
}

public sealed class TaskChangeDto
{
    public Guid OperationId { get; set; } = Guid.NewGuid();
    public string OperationType { get; set; } = string.Empty; // Create|Update|Delete
    public Guid TaskId { get; set; }
    public string? BaseRowVersion { get; set; }
    public string Actor { get; set; } = string.Empty;
    public DateTime ClientTimestampUtc { get; set; } = DateTime.UtcNow;
    public TaskPayloadDto? Task { get; set; }
    public TaskPayloadDto? BaseTask { get; set; }
}

public sealed class TaskPayloadDto
{
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = "backlog";
    public string Priority { get; set; } = "P2";
    public string Owner { get; set; } = string.Empty;
    public string ToolId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string ShortRemark { get; set; } = string.Empty;
    public string Type { get; set; } = "Hold Disposition";
    public string Category { get; set; } = "MES";
    public string Team { get; set; } = "MES";
    public string Shift { get; set; } = "Day";
}
