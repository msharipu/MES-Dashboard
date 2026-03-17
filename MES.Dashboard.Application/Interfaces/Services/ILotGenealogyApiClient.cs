using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface ILotGenealogyApiClient
{
    Task<LotGenealogyResolveResponse> ResolveAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken = default);
    Task<LotGenealogyTreeResponse> GetTreeAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken = default);
    Task<byte[]> ExportCsvAsync(LotGenealogyExportRequest request, CancellationToken cancellationToken = default);
}
