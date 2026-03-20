using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Application.Tasks.Contracts;

public sealed class OutboxEntry
{
    public Guid OutboxId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public string Status { get; set; } = OutboxStatuses.Pending;
    public int RetryCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
