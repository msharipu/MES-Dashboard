using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Infrastructure.Sync;

namespace MauiApp1.PlatformServices;

public sealed class SecureStorageSyncClientSecretProvider(SyncFeatureOptions options) : ISyncClientSecretProvider
{
    public async Task<string?> GetClientSecretAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.IsNullOrWhiteSpace(options.SyncClientSecretStorageKey))
        {
            try
            {
                var storedSecret = await SecureStorage.Default.GetAsync(options.SyncClientSecretStorageKey);
                if (!string.IsNullOrWhiteSpace(storedSecret))
                {
                    return storedSecret;
                }
            }
            catch
            {
                // Fall back to configuration for development or unsupported platforms.
            }
        }

        return string.IsNullOrWhiteSpace(options.SyncClientSecret)
            ? null
            : options.SyncClientSecret;
    }
}
