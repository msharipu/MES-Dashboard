namespace MES.Dashboard.Domain.Tasks;

public sealed class Task
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = "backlog";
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
    public List<TaskAttachment> Attachments { get; set; } = new();

    public int PriorityRank => Priority switch
    {
        "P0" => 0,
        "P1" => 1,
        "P2" => 2,
        "P3" => 3,
        _ => 9
    };

    public bool IsUnassigned => string.IsNullOrWhiteSpace(Owner);
}
