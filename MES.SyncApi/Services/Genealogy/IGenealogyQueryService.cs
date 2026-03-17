using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public interface IGenealogyQueryService
{
    Task<GenealogyResolvedLotContext?> ResolveLotIdAsync(string lotId, CancellationToken cancellationToken);
    Task<GenealogyResolvedLotContext?> ResolveWaferIdAsync(string waferId, CancellationToken cancellationToken);
    Task<GenealogyResolvedLotContext?> ResolveBoxIdAsync(string boxId, CancellationToken cancellationToken);
    Task<string?> GetCustomerIdByLotIdAsync(string lotId, CancellationToken cancellationToken);
    Task<GenealogyLotSnapshot?> GetLotSnapshotAsync(string lotId, string? operId, CancellationToken cancellationToken);
    Task<IReadOnlyList<GenealogyParentCandidate>> GetParentCandidatesAsync(GenealogyLotSnapshot snapshot, CancellationToken cancellationToken);
    Task<string?> GetOperationNameAsync(string operId, CancellationToken cancellationToken);
    Task<decimal?> GetLossQtyAsync(string lotId, string? operId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetPanelOrSubPanelIdsAsync(string lotId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetReelIdsAsync(string lotId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetBoxIdsAsync(string lotId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LotGenealogyTimelineEntryDto>> GetTimelineEntriesAsync(string lotId, string? operId, CancellationToken cancellationToken);
}
