namespace MauiApp1.Services;

public sealed class SyncTelemetrySnapshot
{
    public int PendingOutboxCount { get; set; }
    public int PendingAttachmentCount { get; set; }
    public int OpenConflictCount { get; set; }
    public long TotalRuns { get; set; }
    public long SuccessfulRuns { get; set; }
    public long FailedRuns { get; set; }
    public long ConflictCount { get; set; }
    public long ShortCircuits { get; set; }
    public bool CircuitOpen { get; set; }
    public DateTime? CircuitOpenedUntilUtc { get; set; }
    public double LastRunDurationMs { get; set; }
    public double LastHttpLatencyMs { get; set; }
}
