namespace MauiApp1.Services;

public interface ISyncOrchestrator
{
    Task StartAsync(CancellationToken cancellationToken = default);
    Task RunOnceAsync(CancellationToken cancellationToken = default);
    Task TriggerManualSyncAsync(CancellationToken cancellationToken = default);
}
