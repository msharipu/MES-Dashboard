using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncTelemetryService
{
    void RecordQueueDepths(int pendingOutbox, int pendingAttachments, int openConflicts);
    void RecordRun(TimeSpan duration, bool success, string? errorSummary = null);
    void RecordHttpLatency(string operationName, TimeSpan latency, bool success);
    void RecordConflict();
    void RecordCircuitOpened(TimeSpan cooldown);
    void RecordShortCircuit();
    void RecordCircuitClosed();
    SyncTelemetrySnapshot GetSnapshot();
}
