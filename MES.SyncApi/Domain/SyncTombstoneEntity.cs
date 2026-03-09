using System.ComponentModel.DataAnnotations;

namespace MES.SyncApi.Domain;

public sealed class SyncTombstoneEntity
{
    [Key]
    public long TombstoneId { get; set; }

    [MaxLength(64)]
    public string EntityType { get; set; } = "Task";

    public Guid EntityId { get; set; }

    public DateTime DeletedAt { get; set; }
}
