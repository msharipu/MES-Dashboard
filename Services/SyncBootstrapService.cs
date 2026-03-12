using Microsoft.Extensions.Logging;

namespace MauiApp1.Services;

public sealed class SyncBootstrapService(
    ISyncOrchestrator syncOrchestrator,
    ILogger<SyncBootstrapService> logger) : ISyncBootstrapService
{
    private readonly SemaphoreSlim _startGate = new(1, 1);
    private bool _started;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_started)
        {
            return;
        }

        await _startGate.WaitAsync(cancellationToken);
        try
        {
            if (_started)
            {
                return;
            }

            logger.LogInformation("Starting sync orchestrator after local initialization.");
            await syncOrchestrator.StartAsync(cancellationToken);
            _started = true;
            logger.LogInformation("Sync orchestrator startup completed.");
        }
        finally
        {
            _startGate.Release();
        }
    }
}
