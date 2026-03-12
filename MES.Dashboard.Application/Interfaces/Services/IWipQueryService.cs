using MES.Dashboard.Application.Operations.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface IWipQueryService
{
    Task<List<WipRow>> GetWipAsync();
}
