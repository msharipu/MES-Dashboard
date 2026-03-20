namespace MES.Dashboard.Application.Operations.Contracts;

public class PortDetail
{
    public const string ContextName = OperationsBoundedContexts.ToolUtilization;

    public string AscObjId { get; set; } = string.Empty;
    public string RsvObjId { get; set; } = string.Empty;
    public string PortCmf1 { get; set; } = string.Empty;
    public string PortCmf2 { get; set; } = string.Empty;
    public string PortCmf5 { get; set; } = string.Empty;
    public string PortCmf6 { get; set; } = string.Empty;
    public string PortCmf7 { get; set; } = string.Empty;
    public string PortCmf8 { get; set; } = string.Empty;
    public string PortCmf9 { get; set; } = string.Empty;
    public string PortCmf10 { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public string PortDesc { get; set; } = string.Empty;
    public string ResId { get; set; } = string.Empty;
    public string SubresId { get; set; } = string.Empty;
    public string CrrId { get; set; } = string.Empty;
    public string CreateUserId { get; set; } = string.Empty;
    public string UpdateUserId { get; set; } = string.Empty;
    public string CreateTime { get; set; } = string.Empty;
    public string UpdateTime { get; set; } = string.Empty;
    public string PortId { get; set; } = string.Empty;
    public string TrsState { get; set; } = string.Empty;
    public int? PortSeq { get; set; }
    public long? LastHistSeq { get; set; }
    public string AscState { get; set; } = string.Empty;
    public string AccState { get; set; } = string.Empty;
    public string RsvState { get; set; } = string.Empty;
    public string BcrStatusFlag { get; set; } = string.Empty;
    public string PortType { get; set; } = string.Empty;
}
