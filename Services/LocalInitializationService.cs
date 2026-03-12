using MES.Dashboard.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace MauiApp1.Services;

public sealed class LocalInitializationService(
    DatabaseService databaseService,
    ILogger<LocalInitializationService> logger) : ILocalInitializationService
{
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private bool _initialized;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        await _initGate.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
            {
                return;
            }

            logger.LogInformation("Initializing local dashboard database.");
            await databaseService.InitializeAsync();
            _initialized = true;
            logger.LogInformation("Local dashboard database initialization completed.");
        }
        finally
        {
            _initGate.Release();
        }
    }
}
