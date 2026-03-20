namespace MES.Dashboard.Domain.Tasks;

public sealed class TaskAttachment
{
    public Guid AttachmentId { get; set; }
    public Guid TaskId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string MimeType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string ContentHashSha256 { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSyncedAt { get; set; }
    public DateTime? ServerUpdatedAt { get; set; }

    public void PrepareForSave(Guid taskId, DateTime utcNow)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException("Task id cannot be empty.", nameof(taskId));
        }

        AttachmentId = AttachmentId == Guid.Empty ? Guid.NewGuid() : AttachmentId;
        TaskId = taskId;
        FileName = RequireText(FileName, nameof(FileName));
        StoragePath = RequireText(StoragePath, nameof(StoragePath));
        MimeType = NormalizeWithDefault(MimeType, "application/octet-stream");
        ContentHashSha256 = NormalizeOptionalText(ContentHashSha256);

        if (CreatedAt == default)
        {
            CreatedAt = utcNow;
        }
    }

    public void MarkSynced(DateTime utcNow) => LastSyncedAt = utcNow;

    public void MarkServerUpdated(DateTime utcNow) => ServerUpdatedAt = utcNow;

    private static string NormalizeOptionalText(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    private static string NormalizeWithDefault(string value, string defaultValue)
    {
        var normalized = NormalizeOptionalText(value);
        return string.IsNullOrWhiteSpace(normalized) ? defaultValue : normalized;
    }

    private static string RequireText(string value, string parameterName)
    {
        var normalized = NormalizeOptionalText(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{parameterName} cannot be empty.", parameterName);
        }

        return normalized;
    }
}
