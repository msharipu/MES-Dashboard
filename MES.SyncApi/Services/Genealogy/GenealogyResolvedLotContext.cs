namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyResolvedLotContext
{
    public string ResolvedLotId { get; init; } = string.Empty;
    public string? ResolvedOperId { get; init; }
    public string? ResolvedCustomerId { get; init; }
}
