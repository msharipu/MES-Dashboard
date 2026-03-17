using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public interface IGenealogyEnrichmentService
{
    Task EnrichAsync(LotGenealogyTreeResponse response, bool includeTimeline, CancellationToken cancellationToken);
}
