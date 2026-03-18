using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncTelemetryService
{
    void RecordQueueDepths(int pendingOutbox, int pendingAttachments, int openConflicts);
    void RecordRun(TimeSpan duration, bool success, string? errorSummary = null);
    void RecordPush(TimeSpan duration, bool success);
    void RecordPull(TimeSpan duration, bool success);
    void RecordSkippedItems(int skippedTaskDeltas, int skippedAttachmentDeltas, int skippedTaskTombstones, int skippedAttachmentTombstones);
    void RecordHttpLatency(string operationName, TimeSpan latency, bool success);
    void RecordConflict();
    void RecordCircuitOpened(TimeSpan cooldown);
    void RecordShortCircuit();
    void RecordCircuitClosed();
    SyncTelemetrySnapshot GetSnapshot();
}
