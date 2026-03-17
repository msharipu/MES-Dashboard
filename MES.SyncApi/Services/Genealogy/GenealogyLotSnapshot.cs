namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyLotSnapshot
{
    public string LotId { get; init; } = string.Empty;
    public string? Product { get; init; }
    public string? LotType { get; init; }
    public string? Stage { get; init; }
    public string? OperId { get; init; }
    public decimal? Qty1 { get; init; }
    public decimal? Qty2 { get; init; }
    public decimal? Qty3 { get; init; }
    public decimal? StartQty2 { get; init; }
    public string? CustomerId { get; init; }
    public bool IsCurrentSnapshot { get; init; }
}
