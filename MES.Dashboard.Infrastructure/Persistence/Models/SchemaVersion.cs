using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Models;

[Table("SchemaVersion")]
public sealed class SchemaVersion
{
    [PrimaryKey]
    public int Id { get; set; }

    public int Version { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
