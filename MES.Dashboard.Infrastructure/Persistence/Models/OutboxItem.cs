using SQLite;

using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("Outbox")]
public sealed class OutboxItem
{
    [PrimaryKey]
    public Guid OutboxId { get; set; }

    [Indexed]
    public string EntityType { get; set; } = string.Empty;

    [Indexed]
    public Guid EntityId { get; set; }

    [NotNull]
    public string OperationType { get; set; } = string.Empty;

    [NotNull]
    public string PayloadJson { get; set; } = string.Empty;

    [Indexed]
    public string Status { get; set; } = OutboxStatuses.Pending;

    public int RetryCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
