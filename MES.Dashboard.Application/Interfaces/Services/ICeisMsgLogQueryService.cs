using MES.Dashboard.Application.Operations.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface ICeisMsgLogQueryService
{
    Task<List<CeisMsgLog>> GetLogsAsync(DateTime from, DateTime to, string? toolId = null, string? service = null);
}
