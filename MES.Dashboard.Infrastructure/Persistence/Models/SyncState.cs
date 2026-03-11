using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("SyncState")]
public sealed class SyncState
{
    [PrimaryKey]
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
