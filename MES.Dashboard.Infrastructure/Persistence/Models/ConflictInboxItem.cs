using SQLite;

using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("ConflictInbox")]
public sealed class ConflictInboxItem
{
    [PrimaryKey]
    public Guid ConflictId { get; set; }

    [Indexed]
    public Guid TaskId { get; set; }

    public Guid? OutboxId { get; set; }

    [Indexed]
    public string Status { get; set; } = ConflictInboxStatuses.Open;

    public string OperationType { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ConflictFieldsJson { get; set; } = "[]";
    public string LocalPayloadJson { get; set; } = string.Empty;
    public string? ServerPayloadJson { get; set; }
    public string? ServerRowVersion { get; set; }
    public string Actor { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
