using System.ComponentModel.DataAnnotations;

namespace MES.SyncApi.Domain;

public sealed class SyncAttachmentUploadSessionEntity
{
    [Key]
    public Guid AttachmentId { get; set; }

    public Guid TaskId { get; set; }

    [MaxLength(260)]
    public string FileName { get; set; } = string.Empty;

    [MaxLength(128)]
    public string MimeType { get; set; } = "application/octet-stream";

    public long SizeBytes { get; set; }

    [MaxLength(128)]
    public string ContentHashSha256 { get; set; } = string.Empty;

    [MaxLength(512)]
    public string TempPath { get; set; } = string.Empty;

    public long UploadedBytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
