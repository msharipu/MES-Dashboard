using System.Diagnostics.Metrics;
using System.Threading;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncTelemetryService : ISyncTelemetryService, IDisposable
{
    private readonly Meter _meter = new("MauiApp1.Sync", "1.0.0");
    private readonly Counter<long> _syncRuns;
    private readonly Counter<long> _syncFailures;
    private readonly Counter<long> _syncConflicts;
    private readonly Counter<long> _shortCircuits;
    private readonly Histogram<double> _runLatencyMs;
    private readonly Histogram<double> _httpLatencyMs;
    private readonly SyncTelemetrySnapshot _snapshot = new();
    private long _totalRuns;
    private long _successfulRuns;
    private long _failedRuns;
    private long _conflictCount;
    private long _shortCircuitCount;

    public SyncTelemetryService()
    {
        _syncRuns = _meter.CreateCounter<long>("sync_runs_total");
        _syncFailures = _meter.CreateCounter<long>("sync_failures_total");
        _syncConflicts = _meter.CreateCounter<long>("sync_conflicts_total");
        _shortCircuits = _meter.CreateCounter<long>("sync_circuit_short_circuits_total");
        _runLatencyMs = _meter.CreateHistogram<double>("sync_run_duration_ms");
        _httpLatencyMs = _meter.CreateHistogram<double>("sync_http_latency_ms");

        _meter.CreateObservableGauge("sync_outbox_queue_depth", () => _snapshot.PendingOutboxCount);
        _meter.CreateObservableGauge("sync_attachment_queue_depth", () => _snapshot.PendingAttachmentCount);
        _meter.CreateObservableGauge("sync_conflict_queue_depth", () => _snapshot.OpenConflictCount);
    }

    public void RecordQueueDepths(int pendingOutbox, int pendingAttachments, int openConflicts)
    {
        _snapshot.PendingOutboxCount = pendingOutbox;
        _snapshot.PendingAttachmentCount = pendingAttachments;
        _snapshot.OpenConflictCount = openConflicts;
    }

    public void RecordRun(TimeSpan duration, bool success, string? errorSummary = null)
    {
        _syncRuns.Add(1);
        _runLatencyMs.Record(duration.TotalMilliseconds);
        Interlocked.Increment(ref _totalRuns);
        _snapshot.LastRunDurationMs = duration.TotalMilliseconds;
        _snapshot.TotalRuns = _totalRuns;

        if (success)
        {
            Interlocked.Increment(ref _successfulRuns);
            _snapshot.SuccessfulRuns = _successfulRuns;
            _snapshot.LastSuccessfulRunUtc = DateTime.UtcNow;
            _snapshot.LastErrorSummary = null;
            return;
        }

        _syncFailures.Add(1);
        Interlocked.Increment(ref _failedRuns);
        _snapshot.FailedRuns = _failedRuns;
        _snapshot.LastFailedRunUtc = DateTime.UtcNow;
        _snapshot.LastErrorSummary = errorSummary;
    }

    public void RecordPush(TimeSpan duration, bool success)
    {
        _snapshot.LastPushDurationMs = duration.TotalMilliseconds;
        if (success)
        {
            _snapshot.LastSuccessfulPushUtc = DateTime.UtcNow;
        }
    }

    public void RecordPull(TimeSpan duration, bool success)
    {
        _snapshot.LastPullDurationMs = duration.TotalMilliseconds;
        if (success)
        {
            _snapshot.LastSuccessfulPullUtc = DateTime.UtcNow;
        }
    }

    public void RecordSkippedItems(int skippedTaskDeltas, int skippedAttachmentDeltas, int skippedTaskTombstones, int skippedAttachmentTombstones)
    {
        _snapshot.SkippedTaskDeltaCount = skippedTaskDeltas;
        _snapshot.SkippedAttachmentDeltaCount = skippedAttachmentDeltas;
        _snapshot.SkippedTaskTombstoneCount = skippedTaskTombstones;
        _snapshot.SkippedAttachmentTombstoneCount = skippedAttachmentTombstones;
    }

    public void RecordHttpLatency(string operationName, TimeSpan latency, bool success)
    {
        _httpLatencyMs.Record(latency.TotalMilliseconds, new KeyValuePair<string, object?>("operation", operationName),
            new KeyValuePair<string, object?>("success", success));
        _snapshot.LastHttpLatencyMs = latency.TotalMilliseconds;
    }

    public void RecordConflict()
    {
        _syncConflicts.Add(1);
        Interlocked.Increment(ref _conflictCount);
        _snapshot.ConflictCount = _conflictCount;
    }

    public void RecordCircuitOpened(TimeSpan cooldown)
    {
        _snapshot.CircuitOpen = true;
        _snapshot.CircuitOpenedUntilUtc = DateTime.UtcNow.Add(cooldown);
    }

    public void RecordShortCircuit()
    {
        _shortCircuits.Add(1);
        Interlocked.Increment(ref _shortCircuitCount);
        _snapshot.ShortCircuits = _shortCircuitCount;
    }

    public void RecordCircuitClosed()
    {
        _snapshot.CircuitOpen = false;
        _snapshot.CircuitOpenedUntilUtc = null;
    }

    public SyncTelemetrySnapshot GetSnapshot()
    {
        return new SyncTelemetrySnapshot
        {
            PendingOutboxCount = _snapshot.PendingOutboxCount,
            PendingAttachmentCount = _snapshot.PendingAttachmentCount,
            OpenConflictCount = _snapshot.OpenConflictCount,
            TotalRuns = _snapshot.TotalRuns,
            SuccessfulRuns = _snapshot.SuccessfulRuns,
            FailedRuns = _snapshot.FailedRuns,
            ConflictCount = _snapshot.ConflictCount,
            ShortCircuits = _snapshot.ShortCircuits,
            CircuitOpen = _snapshot.CircuitOpen,
            CircuitOpenedUntilUtc = _snapshot.CircuitOpenedUntilUtc,
            LastRunDurationMs = _snapshot.LastRunDurationMs,
            LastPushDurationMs = _snapshot.LastPushDurationMs,
            LastPullDurationMs = _snapshot.LastPullDurationMs,
            LastHttpLatencyMs = _snapshot.LastHttpLatencyMs,
            LastSuccessfulRunUtc = _snapshot.LastSuccessfulRunUtc,
            LastSuccessfulPushUtc = _snapshot.LastSuccessfulPushUtc,
            LastSuccessfulPullUtc = _snapshot.LastSuccessfulPullUtc,
            LastFailedRunUtc = _snapshot.LastFailedRunUtc,
            SkippedTaskDeltaCount = _snapshot.SkippedTaskDeltaCount,
            SkippedAttachmentDeltaCount = _snapshot.SkippedAttachmentDeltaCount,
            SkippedTaskTombstoneCount = _snapshot.SkippedTaskTombstoneCount,
            SkippedAttachmentTombstoneCount = _snapshot.SkippedAttachmentTombstoneCount,
            LastErrorSummary = _snapshot.LastErrorSummary
        };
    }

    public void Dispose()
    {
        _meter.Dispose();
    }
}
