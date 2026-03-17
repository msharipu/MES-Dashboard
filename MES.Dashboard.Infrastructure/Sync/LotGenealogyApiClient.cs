using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class LotGenealogyApiClient(ISyncApiClient syncApiClient) : ILotGenealogyApiClient
{
    public Task<LotGenealogyResolveResponse> ResolveAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken = default)
    {
        return syncApiClient.PostJsonAsync<LotGenealogySearchRequest, LotGenealogyResolveResponse>(
            "api/v1/genealogy/resolve",
            request,
            cancellationToken);
    }

    public Task<LotGenealogyTreeResponse> GetTreeAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken = default)
    {
        return syncApiClient.PostJsonAsync<LotGenealogySearchRequest, LotGenealogyTreeResponse>(
            "api/v1/genealogy/tree",
            request,
            cancellationToken);
    }

    public Task<byte[]> ExportCsvAsync(LotGenealogyExportRequest request, CancellationToken cancellationToken = default)
    {
        return syncApiClient.PostBytesAsync(
            "api/v1/genealogy/export",
            request,
            cancellationToken);
    }
}
