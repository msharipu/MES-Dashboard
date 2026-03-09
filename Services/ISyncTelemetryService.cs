namespace MauiApp1.Services;

public interface ISyncTelemetryService
{
    void RecordQueueDepths(int pendingOutbox, int pendingAttachments, int openConflicts);
    void RecordRun(TimeSpan duration, bool success);
    void RecordHttpLatency(string operationName, TimeSpan latency, bool success);
    void RecordConflict();
    void RecordCircuitOpened(TimeSpan cooldown);
    void RecordShortCircuit();
    void RecordCircuitClosed();
    SyncTelemetrySnapshot GetSnapshot();
}
