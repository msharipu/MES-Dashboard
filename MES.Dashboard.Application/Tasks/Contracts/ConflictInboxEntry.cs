using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Application.Tasks.Contracts;

public sealed class ConflictInboxEntry
{
    public Guid ConflictId { get; set; }
    public Guid TaskId { get; set; }
    public Guid? OutboxId { get; set; }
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
