namespace MES.Dashboard.Application.Operations.Contracts;

public class MesTool
{
    public const string ContextName = OperationsBoundedContexts.ToolUtilization;

    public string ResId { get; set; } = string.Empty;
    public string ResDesc { get; set; } = string.Empty;
    public string ResType { get; set; } = string.Empty;
    public string ResGrp1 { get; set; } = string.Empty;
    public string ResGrp2 { get; set; } = string.Empty;
    public string ResGrp3 { get; set; } = string.Empty;
    public string ResGrp4 { get; set; } = string.Empty;
    public string ResGrp5 { get; set; } = string.Empty;
    public string ResCmf1 { get; set; } = string.Empty;
    public string ResCmf2 { get; set; } = string.Empty;
    public string ResCmf3 { get; set; } = string.Empty;
    public string ResCmf4 { get; set; } = string.Empty;
    public string ResCmf5 { get; set; } = string.Empty;
    public string ResCmf6 { get; set; } = string.Empty;
    public string ResCmf7 { get; set; } = string.Empty;
    public string ResCmf8 { get; set; } = string.Empty;
    public string ResCmf9 { get; set; } = string.Empty;
    public string ResCmf10 { get; set; } = string.Empty;
    public string ResCmf11 { get; set; } = string.Empty;
    public string ResCmf12 { get; set; } = string.Empty;
    public string ResCmf13 { get; set; } = string.Empty;
    public string ResCmf14 { get; set; } = string.Empty;
    public string ResCmf15 { get; set; } = string.Empty;
    public string ResCmf16 { get; set; } = string.Empty;
    public string ResCmf17 { get; set; } = string.Empty;
    public string ResCmf18 { get; set; } = string.Empty;
    public string ResCmf19 { get; set; } = string.Empty;
    public string ResCmf20 { get; set; } = string.Empty;
    public string AreaId { get; set; } = string.Empty;
    public string SubAreaId { get; set; } = string.Empty;
    public string PmSchEnableFlag { get; set; } = string.Empty;
    public string CreateUserId { get; set; } = string.Empty;
    public string CreateTime { get; set; } = string.Empty;
    public string UpdateUserId { get; set; } = string.Empty;
    public string UpdateTime { get; set; } = string.Empty;
    public string ResUpDownFlag { get; set; } = string.Empty;
    public string ResPriSts { get; set; } = string.Empty;
    public string ResSts1 { get; set; } = string.Empty;
    public string ResSts2 { get; set; } = string.Empty;
    public string ResSts3 { get; set; } = string.Empty;
    public string ResSts4 { get; set; } = string.Empty;
    public string ResSts5 { get; set; } = string.Empty;
    public string ResSts6 { get; set; } = string.Empty;
    public string ResSts7 { get; set; } = string.Empty;
    public string ResSts8 { get; set; } = string.Empty;
    public string ResSts9 { get; set; } = string.Empty;
    public string ResSts10 { get; set; } = string.Empty;
    public string ResCtrlMode { get; set; } = string.Empty;
    public string ResProcMode { get; set; } = string.Empty;
    public string LastRecipeId { get; set; } = string.Empty;
    public int ProcCount { get; set; }
    public string LastStartTime { get; set; } = string.Empty;
    public string LastEndTime { get; set; } = string.Empty;
    public string LastDownTime { get; set; } = string.Empty;
    public string LastEventId { get; set; } = string.Empty;
    public string LastEventTime { get; set; } = string.Empty;
    public string ResShortDesc { get; set; } = string.Empty;
    public List<PortDetail> Ports { get; set; } = new();
}
