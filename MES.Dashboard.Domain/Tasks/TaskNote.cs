namespace MES.Dashboard.Domain.Tasks;

public sealed class TaskNote
{
    public Guid NoteId { get; set; }
    public Guid TaskId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public static TaskNote Create(Guid taskId, string content, string createdBy, DateTime utcNow)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException("Task id cannot be empty.", nameof(taskId));
        }

        var normalizedContent = NormalizeRequiredText(content, nameof(content));
        var normalizedCreatedBy = NormalizeRequiredText(createdBy, nameof(createdBy));

        return new TaskNote
        {
            NoteId = Guid.NewGuid(),
            TaskId = taskId,
            Content = normalizedContent,
            CreatedBy = normalizedCreatedBy,
            CreatedAt = utcNow
        };
    }

    private static string NormalizeRequiredText(string value, string parameterName)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{parameterName} cannot be empty.", parameterName);
        }

        return normalized;
    }
}
