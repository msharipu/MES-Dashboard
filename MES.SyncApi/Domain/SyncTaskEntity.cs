using System.ComponentModel.DataAnnotations;

namespace MES.SyncApi.Domain;

public sealed class SyncTaskEntity
{
    [Key]
    public Guid TaskId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(32)]
    public string Status { get; set; } = "backlog";

    [MaxLength(32)]
    public string Priority { get; set; } = "P2";

    [MaxLength(128)]
    public string Owner { get; set; } = string.Empty;

    [MaxLength(64)]
    public string ToolId { get; set; } = string.Empty;

    [MaxLength(64)]
    public string LotId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }

    [MaxLength(2000)]
    public string ShortRemark { get; set; } = string.Empty;

    [MaxLength(64)]
    public string Type { get; set; } = "Hold Disposition";

    [MaxLength(64)]
    public string Category { get; set; } = "MES";

    [MaxLength(64)]
    public string Team { get; set; } = "MES";

    [MaxLength(32)]
    public string Shift { get; set; } = "Day";

    public DateTime UpdatedAt { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
