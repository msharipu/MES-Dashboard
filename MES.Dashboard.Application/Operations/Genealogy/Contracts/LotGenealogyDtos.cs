namespace MES.Dashboard.Application.Operations.Genealogy.Contracts;

public sealed class LotGenealogyResolveResponse
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public GenealogySearchType SearchType { get; init; }
    public string SearchValue { get; init; } = string.Empty;
    public string? ResolvedLotId { get; init; }
    public string? ResolvedOperId { get; init; }
    public string? ResolvedCustomerId { get; init; }
    public List<LotGenealogyWarningDto> Warnings { get; init; } = new();
}

public sealed class LotGenealogyTreeResponse
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public GenealogySearchType SearchType { get; set; }
    public string SearchValue { get; set; } = string.Empty;
    public string? ResolvedLotId { get; set; }
    public string? ResolvedOperId { get; set; }
    public string? ResolvedCustomerId { get; set; }
    public List<LotGenealogyWarningDto> Warnings { get; set; } = new();
    public LotGenealogyNodeDto? Tree { get; set; }
    public List<LotGenealogyTimelineSectionDto> TimelineSections { get; set; } = new();
}

public sealed class LotGenealogyNodeDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public string NodeId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public string LotType { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string OperId { get; set; } = string.Empty;
    public string OperName { get; set; } = string.Empty;
    public LotGenealogyQuantityDto Quantity { get; set; } = new();
    public List<string> PanelOrSubPanelIds { get; set; } = new();
    public List<string> ReelIds { get; set; } = new();
    public List<string> BoxIds { get; set; } = new();
    public LotGenealogyEdgeDto? RelationshipToParent { get; set; }
    public List<LotGenealogyNodeDto> Children { get; set; } = new();
}

public sealed class LotGenealogyQuantityDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public decimal? Qty1 { get; set; }
    public decimal? Qty2 { get; set; }
    public decimal? Qty3 { get; set; }
    public decimal? StartQty2 { get; set; }
    public decimal? LossQty { get; set; }
}

public sealed class LotGenealogyEdgeDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public string ParentLotId { get; init; } = string.Empty;
    public string ChildLotId { get; init; } = string.Empty;
    public string ParentOperId { get; init; } = string.Empty;
    public string ChildOperId { get; init; } = string.Empty;
    public GenealogyRelationshipSource RelationshipSource { get; init; }
    public GenealogyEventType EventType { get; init; }
    public string DisplayLabel { get; set; } = string.Empty;
    public bool IsInferred { get; init; }
    public bool IsRework { get; init; }
    public bool IsRepeatedLot { get; init; }
    public List<LotGenealogyWarningDto> Warnings { get; init; } = new();
}

public sealed class LotGenealogyTimelineSectionDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public string NodeId { get; set; } = string.Empty;
    public string LotId { get; set; } = string.Empty;
    public string OperId { get; set; } = string.Empty;
    public string OperName { get; set; } = string.Empty;
    public List<LotGenealogyTimelineEntryDto> Entries { get; set; } = new();
}

public sealed class LotGenealogyTimelineEntryDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public long? HistSeq { get; set; }
    public DateTimeOffset? TranTime { get; set; }
    public string TranCode { get; set; } = string.Empty;
    public string OperId { get; set; } = string.Empty;
    public string OperName { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public decimal? OldQty2 { get; set; }
    public decimal? Qty2 { get; set; }
    public GenealogyEventType EventType { get; set; } = GenealogyEventType.Unknown;
}

public sealed class LotGenealogyWarningDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public GenealogyWarningCode Code { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed class LotGenealogyExportRowDto
{
    public const string ContextName = GenealogyBoundedContexts.Genealogy;
    public string SearchType { get; init; } = string.Empty;
    public string SearchValue { get; init; } = string.Empty;
    public string ResolvedLotId { get; init; } = string.Empty;
    public string ParentLotId { get; init; } = string.Empty;
    public string ChildLotId { get; init; } = string.Empty;
    public string ParentOperId { get; init; } = string.Empty;
    public string ChildOperId { get; init; } = string.Empty;
    public string ParentOperName { get; init; } = string.Empty;
    public string ChildOperName { get; init; } = string.Empty;
    public string RelationshipEventType { get; init; } = string.Empty;
    public string RelationshipSource { get; init; } = string.Empty;
    public bool IsInferred { get; init; }
    public bool IsRework { get; init; }
    public bool IsRepeatedLot { get; init; }
    public decimal? ParentQty1 { get; init; }
    public decimal? ParentQty2 { get; init; }
    public decimal? ParentStartQty2 { get; init; }
    public decimal? ParentLossQty { get; init; }
    public decimal? ChildQty1 { get; init; }
    public decimal? ChildQty2 { get; init; }
    public decimal? ChildStartQty2 { get; init; }
    public decimal? ChildLossQty { get; init; }
    public string PanelOrSubPanelIds { get; init; } = string.Empty;
    public string ReelIds { get; init; } = string.Empty;
    public string BoxIds { get; init; } = string.Empty;
    public string Warnings { get; init; } = string.Empty;
}
