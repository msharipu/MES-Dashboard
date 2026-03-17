using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyParentCandidate
{
    public string ParentLotId { get; init; } = string.Empty;
    public string? ParentOperId { get; init; }
    public string ChildLotId { get; init; } = string.Empty;
    public string? ChildOperId { get; init; }
    public GenealogyRelationshipSource RelationshipSource { get; init; }
    public GenealogyEventType EventType { get; init; }
    public bool IsInferred { get; init; }
    public bool IsRework { get; init; }
    public DateTimeOffset? TranTime { get; init; }
    public long? HistSeq { get; init; }
    public string Evidence { get; init; } = string.Empty;
}
