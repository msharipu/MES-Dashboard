using MES.Dashboard.Application.Operations.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface ICeisLogQueryService
{
    Task<List<CeisLogRow>> GetLogsAsync(DateTime from, DateTime to, string? toolId = null, string? lotId = null);
}
