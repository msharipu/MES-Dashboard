using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public interface IGenealogyTraversalService
{
    Task ValidateRequestAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken);
    Task<LotGenealogyTreeResponse> BuildTreeAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken);
}
