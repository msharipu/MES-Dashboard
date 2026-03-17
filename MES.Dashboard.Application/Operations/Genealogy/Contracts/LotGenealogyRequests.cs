namespace MES.Dashboard.Application.Operations.Genealogy.Contracts;

public sealed class LotGenealogySearchRequest
{
    public const int DefaultMaxDepth = 6;

    public GenealogySearchType SearchType { get; init; }
    public string SearchValue { get; init; } = string.Empty;
    public bool IncludeTimeline { get; init; } = true;
    public bool IncludeLoss { get; init; } = true;
    public bool IncludeRework { get; init; } = true;
    public int? MaxDepth { get; init; } = DefaultMaxDepth;
}

public sealed class LotGenealogyExportRequest
{
    public GenealogySearchType SearchType { get; init; }
    public string SearchValue { get; init; } = string.Empty;
    public bool IncludeLoss { get; init; } = true;
    public bool IncludeRework { get; init; } = true;
    public int? MaxDepth { get; init; } = LotGenealogySearchRequest.DefaultMaxDepth;
}
