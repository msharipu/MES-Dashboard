using SQLite;

namespace MauiApp1.Models;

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
