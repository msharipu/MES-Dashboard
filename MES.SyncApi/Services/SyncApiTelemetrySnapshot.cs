namespace MES.SyncApi.Services;

public sealed class SyncApiTelemetrySnapshot
{
    public long PushBatches { get; set; }
    public long PullRequests { get; set; }
    public long AttachmentRegisters { get; set; }
    public long AttachmentUploads { get; set; }
    public long AttachmentDownloads { get; set; }
    public long Conflicts { get; set; }
    public long Rejections { get; set; }
    public double LastPushLatencyMs { get; set; }
    public double LastPullLatencyMs { get; set; }
    public double LastAttachmentLatencyMs { get; set; }
}
