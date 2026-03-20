namespace MES.Dashboard.Application.Operations.Contracts;

public class CeisLogRow
{
    public const string ContextName = OperationsBoundedContexts.CeisLogs;

    public DateTime Timestamp { get; set; }
    public string ToolId { get; set; } = string.Empty;
    public string? PortId { get; set; }
    public string? LotId { get; set; }
    public string? EventType { get; set; }
    public string? Message { get; set; }
    public string? Status { get; set; }
    public string? HostCommand { get; set; }
    public double? DurationSec { get; set; }
    public string? OperatorId { get; set; }
}
