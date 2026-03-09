namespace MES.SyncApi.Options;

public sealed class SyncApiOptions
{
    public const string SectionName = "SyncApi";

    public int MaxBatchSize { get; set; } = 100;
    public int MaxPullItems { get; set; } = 200;
    public string AttachmentStorageRoot { get; set; } = "App_Data/attachments";
    public int AttachmentChunkSizeBytes { get; set; } = 262144;
}
