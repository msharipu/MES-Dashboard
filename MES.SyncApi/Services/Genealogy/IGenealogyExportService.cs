using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public interface IGenealogyExportService
{
    Task ValidateRequestAsync(LotGenealogyExportRequest request, CancellationToken cancellationToken);
    Task<byte[]> ExportCsvAsync(LotGenealogyExportRequest request, CancellationToken cancellationToken);
}
