namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncFeatureOptions
{
    public bool SyncEnabled { get; set; }
    public bool AttachmentSyncEnabled { get; set; }
    public string SyncApiBaseUrl { get; set; } = string.Empty;
    public string SyncClientId { get; set; } = "maui-client";
    public string SyncClientSecret { get; set; } = string.Empty;
    public string SyncClientSecretStorageKey { get; set; } = "mes.sync.client.secret";
    public string SyncTokenEndpoint { get; set; } = string.Empty;
    public string SyncScope { get; set; } = string.Empty;
    public string SyncAudience { get; set; } = string.Empty;
    public string StaticAccessToken { get; set; } = string.Empty;
    public int PushBatchSize { get; set; } = 50;
    public int PullPageSize { get; set; } = 100;
    public int SyncIntervalSeconds { get; set; } = 60;
    public int AttachmentChunkSizeBytes { get; set; } = 262144;
    public int AttachmentQueueBatchSize { get; set; } = 8;
    public int MaxRetryAttempts { get; set; } = 3;
    public int InitialRetryDelayMs { get; set; } = 500;
    public int CircuitBreakerFailureThreshold { get; set; } = 5;
    public int CircuitBreakerCooldownSeconds { get; set; } = 60;
}
