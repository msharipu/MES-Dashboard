using System.ComponentModel.DataAnnotations;

namespace MES.SyncApi.Domain;

public sealed class SyncAttachmentBlobEntity
{
    [Key]
    public Guid BlobId { get; set; }

    [MaxLength(128)]
    public string ContentHashSha256 { get; set; } = string.Empty;

    [MaxLength(512)]
    public string StoragePath { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}
