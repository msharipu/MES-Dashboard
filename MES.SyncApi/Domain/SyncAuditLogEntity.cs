using System.ComponentModel.DataAnnotations;

namespace MES.SyncApi.Domain;

public sealed class SyncAuditLogEntity
{
    [Key]
    public long AuditId { get; set; }

    public Guid BatchId { get; set; }
    public Guid OperationId { get; set; }

    [MaxLength(64)]
    public string EntityType { get; set; } = "Task";

    public Guid EntityId { get; set; }

    [MaxLength(16)]
    public string OperationType { get; set; } = string.Empty;

    [MaxLength(16)]
    public string Outcome { get; set; } = string.Empty;

    [MaxLength(256)]
    public string Actor { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
