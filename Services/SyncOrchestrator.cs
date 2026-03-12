using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MauiApp1.Services;

public sealed class SyncOrchestrator(
    SyncFeatureOptions options,
    ISyncQueueMetricsService syncQueueMetricsService,
    ISyncPushProcessor syncPushProcessor,
    IAttachmentSyncService attachmentSyncService,
    ISyncPullProcessor syncPullProcessor,
    ISyncTelemetryService telemetryService,
    ILogger<SyncOrchestrator> logger) : ISyncOrchestrator, IDisposable
{
    private readonly SyncFeatureOptions _options = options;
    private readonly SemaphoreSlim _runGate = new(1, 1);
    private Timer? _timer;
    private int _started;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.SyncEnabled)
        {
            return;
        }

        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            return;
        }

        await RunOnceAsync(cancellationToken);

        var intervalSeconds = Math.Max(_options.SyncIntervalSeconds, 10);
        _timer = new Timer(_ => _ = SafeRunAsync(), null, TimeSpan.FromSeconds(intervalSeconds), TimeSpan.FromSeconds(intervalSeconds));
    }

    public Task TriggerManualSyncAsync(CancellationToken cancellationToken = default) => RunOnceAsync(cancellationToken);

    public async Task RunOnceAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.SyncEnabled || string.IsNullOrWhiteSpace(_options.SyncApiBaseUrl))
        {
            return;
        }

        if (!await _runGate.WaitAsync(0, cancellationToken))
        {
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await syncQueueMetricsService.RefreshAsync(cancellationToken);
            await syncPushProcessor.ProcessPendingAsync(cancellationToken);
            await attachmentSyncService.ProcessPendingAsync(cancellationToken);
            await syncPullProcessor.PullAndApplyAsync(cancellationToken);
            await attachmentSyncService.ProcessPendingAsync(cancellationToken);
            await syncQueueMetricsService.RefreshAsync(cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordRun(stopwatch.Elapsed, success: true);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            telemetryService.RecordRun(stopwatch.Elapsed, success: false, ex.Message);
            throw;
        }
        finally
        {
            _runGate.Release();
        }
    }

    private async Task SafeRunAsync()
    {
        try
        {
            await RunOnceAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Periodic sync execution failed.");
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _runGate.Dispose();
    }
}
