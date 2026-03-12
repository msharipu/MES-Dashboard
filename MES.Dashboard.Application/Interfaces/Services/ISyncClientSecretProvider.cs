namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncClientSecretProvider
{
    Task<string?> GetClientSecretAsync(CancellationToken cancellationToken = default);
}
