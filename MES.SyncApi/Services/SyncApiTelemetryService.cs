using System.Diagnostics.Metrics;

namespace MES.SyncApi.Services;

public sealed class SyncApiTelemetryService : ISyncApiTelemetryService, IDisposable
{
    private readonly Meter _meter = new("MES.SyncApi", "1.0.0");
    private readonly Counter<long> _pushBatches;
    private readonly Counter<long> _pullRequests;
    private readonly Counter<long> _attachmentRegisters;
    private readonly Counter<long> _attachmentUploads;
    private readonly Counter<long> _attachmentDownloads;
    private readonly Counter<long> _conflicts;
    private readonly Counter<long> _rejections;
    private readonly Counter<long> _downloadBytes;
    private readonly Histogram<double> _pushLatency;
    private readonly Histogram<double> _pullLatency;
    private readonly Histogram<double> _attachmentLatency;
    private readonly SyncApiTelemetrySnapshot _snapshot = new();

    public SyncApiTelemetryService()
    {
        _pushBatches = _meter.CreateCounter<long>("syncapi_push_batches_total");
        _pullRequests = _meter.CreateCounter<long>("syncapi_pull_requests_total");
        _attachmentRegisters = _meter.CreateCounter<long>("syncapi_attachment_registers_total");
        _attachmentUploads = _meter.CreateCounter<long>("syncapi_attachment_uploads_total");
        _attachmentDownloads = _meter.CreateCounter<long>("syncapi_attachment_downloads_total");
        _conflicts = _meter.CreateCounter<long>("syncapi_conflicts_total");
        _rejections = _meter.CreateCounter<long>("syncapi_rejections_total");
        _downloadBytes = _meter.CreateCounter<long>("syncapi_attachment_download_bytes_total");
        _pushLatency = _meter.CreateHistogram<double>("syncapi_push_latency_ms");
        _pullLatency = _meter.CreateHistogram<double>("syncapi_pull_latency_ms");
        _attachmentLatency = _meter.CreateHistogram<double>("syncapi_attachment_latency_ms");
    }

    public void RecordPushBatch(TimeSpan latency)
    {
        _pushBatches.Add(1);
        _pushLatency.Record(latency.TotalMilliseconds);
        _snapshot.PushBatches++;
        _snapshot.LastPushLatencyMs = latency.TotalMilliseconds;
    }

    public void RecordPull(TimeSpan latency)
    {
        _pullRequests.Add(1);
        _pullLatency.Record(latency.TotalMilliseconds);
        _snapshot.PullRequests++;
        _snapshot.LastPullLatencyMs = latency.TotalMilliseconds;
    }

    public void RecordAttachmentRegister(TimeSpan latency)
    {
        _attachmentRegisters.Add(1);
        _attachmentLatency.Record(latency.TotalMilliseconds, new KeyValuePair<string, object?>("operation", "register"));
        _snapshot.AttachmentRegisters++;
        _snapshot.LastAttachmentLatencyMs = latency.TotalMilliseconds;
    }

    public void RecordAttachmentUpload(TimeSpan latency)
    {
        _attachmentUploads.Add(1);
        _attachmentLatency.Record(latency.TotalMilliseconds, new KeyValuePair<string, object?>("operation", "upload"));
        _snapshot.AttachmentUploads++;
        _snapshot.LastAttachmentLatencyMs = latency.TotalMilliseconds;
    }

    public void RecordAttachmentDownload(TimeSpan latency, long bytesTransferred)
    {
        _attachmentDownloads.Add(1);
        _downloadBytes.Add(bytesTransferred);
        _attachmentLatency.Record(latency.TotalMilliseconds, new KeyValuePair<string, object?>("operation", "download"));
        _snapshot.AttachmentDownloads++;
        _snapshot.LastAttachmentLatencyMs = latency.TotalMilliseconds;
    }

    public void RecordConflict()
    {
        _conflicts.Add(1);
        _snapshot.Conflicts++;
    }

    public void RecordRejection()
    {
        _rejections.Add(1);
        _snapshot.Rejections++;
    }

    public SyncApiTelemetrySnapshot GetSnapshot()
    {
        return new SyncApiTelemetrySnapshot
        {
            PushBatches = _snapshot.PushBatches,
            PullRequests = _snapshot.PullRequests,
            AttachmentRegisters = _snapshot.AttachmentRegisters,
            AttachmentUploads = _snapshot.AttachmentUploads,
            AttachmentDownloads = _snapshot.AttachmentDownloads,
            Conflicts = _snapshot.Conflicts,
            Rejections = _snapshot.Rejections,
            LastPushLatencyMs = _snapshot.LastPushLatencyMs,
            LastPullLatencyMs = _snapshot.LastPullLatencyMs,
            LastAttachmentLatencyMs = _snapshot.LastAttachmentLatencyMs
        };
    }

    public void Dispose()
    {
        _meter.Dispose();
    }
}
