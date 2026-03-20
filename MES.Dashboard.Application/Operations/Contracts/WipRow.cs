namespace MES.Dashboard.Application.Operations.Contracts;

public class WipRow
{
    public const string ContextName = OperationsBoundedContexts.WipTracking;

    public string LotId { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Step { get; set; } = string.Empty;
    public string ToolId { get; set; } = string.Empty;
    public int Qty { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
}
