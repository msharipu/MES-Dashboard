namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
