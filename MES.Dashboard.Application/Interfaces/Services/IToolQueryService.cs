using MES.Dashboard.Application.Operations.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface IToolQueryService
{
    Task<List<MesTool>> GetAllToolsAsync();
}
