using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("Tombstones")]
public sealed class Tombstone
{
    [PrimaryKey]
    public Guid TombstoneId { get; set; }

    [Indexed]
    public string EntityType { get; set; } = string.Empty;

    [Indexed]
    public Guid EntityId { get; set; }

    public DateTime DeletedAt { get; set; }
}
