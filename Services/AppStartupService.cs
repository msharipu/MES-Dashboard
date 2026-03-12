using Microsoft.Extensions.Logging;

namespace MauiApp1.Services;

public sealed class AppStartupService(
    ILocalInitializationService localInitializationService,
    ISyncBootstrapService syncBootstrapService,
    StartupStateService startupStateService,
    ILogger<AppStartupService> logger)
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

            startupStateService.MarkInitializing("Preparing local dashboard data...");
            await localInitializationService.InitializeAsync(cancellationToken);
            startupStateService.MarkLocalInitializationComplete();

            try
            {
                await syncBootstrapService.StartAsync(cancellationToken);
                startupStateService.MarkSyncStarted();
                logger.LogInformation("Dashboard startup initialization completed.");
            }
            catch (Exception ex)
            {
                startupStateService.MarkFailed("Local data is ready, but sync bootstrap failed. You can continue working offline and retry later.");
                logger.LogError(ex, "Sync bootstrap failed after local initialization.");
            }

            _initialized = true;
        }
        catch (Exception ex)
        {
            startupStateService.MarkFailed("Startup failed. Local data could not be initialized.");
            logger.LogError(ex, "Dashboard startup initialization failed.");
            throw;
        }
        finally
        {
            _initGate.Release();
        }
    }
}
