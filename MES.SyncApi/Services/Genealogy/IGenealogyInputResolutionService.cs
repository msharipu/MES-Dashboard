using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public interface IGenealogyInputResolutionService
{
    Task ValidateRequestAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken);
    Task<LotGenealogyResolveResponse> ResolveAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken);
}
