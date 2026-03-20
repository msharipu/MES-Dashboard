namespace MES.Dashboard.Application.Operations.Contracts;

public class CeisMsgLog
{
    public const string ContextName = OperationsBoundedContexts.CeisMessageLogs;

    public string ResId { get; set; } = string.Empty;
    public DateTime TranTime { get; set; }
    public int SeqNum { get; set; }
    public string SystemNode { get; set; } = string.Empty;
    public string ServerName { get; set; } = string.Empty;
    public int? SubNo { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string Factory { get; set; } = string.Empty;
    public string? LotId { get; set; }
    public string? MsgId { get; set; }
    public string? MsgType { get; set; }
    public string? MsgText { get; set; }
    public string? MsgCmf1 { get; set; }
    public string? MsgCmf2 { get; set; }
    public string? MsgCmf3 { get; set; }
    public string? MsgCmf4 { get; set; }
    public string? MsgCmf5 { get; set; }
    public string? MsgCmf6 { get; set; }
    public string? MsgCmf7 { get; set; }
    public string? MsgCmf8 { get; set; }
    public string? MsgCmf9 { get; set; }
    public string? MsgCmf10 { get; set; }
    public string? CreateUserId { get; set; }
    public DateTime? CreateTime { get; set; }
    public string? UpdateUserId { get; set; }
    public DateTime? UpdateTime { get; set; }
}
