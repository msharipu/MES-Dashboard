namespace MES.SyncApi.Services;

public interface ISyncApiTelemetryService
{
    void RecordPushBatch(TimeSpan latency);
    void RecordPull(TimeSpan latency);
    void RecordAttachmentRegister(TimeSpan latency);
    void RecordAttachmentUpload(TimeSpan latency);
    void RecordAttachmentDownload(TimeSpan latency, long bytesTransferred);
    void RecordConflict();
    void RecordRejection();
    SyncApiTelemetrySnapshot GetSnapshot();
}
