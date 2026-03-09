namespace MES.SyncApi.Contracts;

public sealed class AttachmentRegisterRequestDto
{
    public Guid AttachmentId { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class AttachmentRegisterResponseDto
{
    public Guid AttachmentId { get; set; }
    public bool IsComplete { get; set; }
    public bool BlobAlreadyExists { get; set; }
    public long UploadedBytes { get; set; }
    public DateTime ServerUpdatedAt { get; set; }
}

public sealed class AttachmentChunkUploadResponseDto
{
    public Guid AttachmentId { get; set; }
    public long UploadedBytes { get; set; }
    public bool IsComplete { get; set; }
    public DateTime? ServerUpdatedAt { get; set; }
}
