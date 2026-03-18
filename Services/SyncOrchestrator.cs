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
            logger.LogInformation("Sync run started.");
            await syncQueueMetricsService.RefreshAsync(cancellationToken);

            var pushStopwatch = Stopwatch.StartNew();
            try
            {
                await syncPushProcessor.ProcessPendingAsync(cancellationToken);
                pushStopwatch.Stop();
                telemetryService.RecordPush(pushStopwatch.Elapsed, success: true);
                logger.LogInformation("Sync push completed in {DurationMs} ms.", pushStopwatch.Elapsed.TotalMilliseconds);
            }
            catch
            {
                pushStopwatch.Stop();
                telemetryService.RecordPush(pushStopwatch.Elapsed, success: false);
                throw;
            }

            var attachmentUploadStopwatch = Stopwatch.StartNew();
            await attachmentSyncService.ProcessPendingAsync(cancellationToken);
            attachmentUploadStopwatch.Stop();
            logger.LogInformation("Attachment sync pass 1 completed in {DurationMs} ms.", attachmentUploadStopwatch.Elapsed.TotalMilliseconds);

            var pullStopwatch = Stopwatch.StartNew();
            try
            {
                await syncPullProcessor.PullAndApplyAsync(cancellationToken);
                pullStopwatch.Stop();
                telemetryService.RecordPull(pullStopwatch.Elapsed, success: true);
                logger.LogInformation("Sync pull/apply completed in {DurationMs} ms.", pullStopwatch.Elapsed.TotalMilliseconds);
            }
            catch
            {
                pullStopwatch.Stop();
                telemetryService.RecordPull(pullStopwatch.Elapsed, success: false);
                throw;
            }

            var attachmentDownloadStopwatch = Stopwatch.StartNew();
            await attachmentSyncService.ProcessPendingAsync(cancellationToken);
            attachmentDownloadStopwatch.Stop();
            logger.LogInformation("Attachment sync pass 2 completed in {DurationMs} ms.", attachmentDownloadStopwatch.Elapsed.TotalMilliseconds);

            await syncQueueMetricsService.RefreshAsync(cancellationToken);
            stopwatch.Stop();
            telemetryService.RecordRun(stopwatch.Elapsed, success: true);
            logger.LogInformation("Sync run completed in {DurationMs} ms.", stopwatch.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            logger.LogError(ex, "Sync run failed after {DurationMs} ms.", stopwatch.Elapsed.TotalMilliseconds);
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
