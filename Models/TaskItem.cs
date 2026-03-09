using SQLite;

namespace MauiApp1.Models;

[Table("Tasks")]
public sealed class TaskItem
{
    [PrimaryKey]
    public Guid TaskId { get; set; }

    [NotNull]
    public string Title { get; set; } = string.Empty;

    [NotNull]
    public string Status { get; set; } = "backlog";

    [NotNull]
    public string Priority { get; set; } = "P2";

    public string Owner { get; set; } = string.Empty;
    public string ToolId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string ShortRemark { get; set; } = string.Empty;

    public string Type { get; set; } = "Hold Disposition";
    public string Category { get; set; } = "MES";
    public string Team { get; set; } = "MES";
    public string Shift { get; set; } = "Day";
    public string ServerRowVersion { get; set; } = string.Empty;

    [Ignore]
    public List<TaskAttachment> Attachments { get; set; } = new();

    [Ignore]
    public int PriorityRank => Priority switch
    {
        "P0" => 0,
        "P1" => 1,
        "P2" => 2,
        "P3" => 3,
        _ => 9
    };

    [Ignore]
    public bool IsUnassigned => string.IsNullOrWhiteSpace(Owner);

    [Ignore]
    public DateTime? DueAt
    {
        get => DueDate;
        set => DueDate = value;
    }

    [Ignore]
    public string Notes
    {
        get => ShortRemark;
        set => ShortRemark = value;
    }
}
