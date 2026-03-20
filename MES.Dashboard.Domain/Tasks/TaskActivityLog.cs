namespace MES.Dashboard.Domain.Tasks;

public sealed class TaskActivityLog
{
    public Guid ActivityId { get; set; }
    public Guid TaskId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string OldValue { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public static TaskActivityLog Create(
        Guid taskId,
        string actionType,
        string oldValue,
        string newValue,
        string user,
        DateTime utcNow)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException("Task id cannot be empty.", nameof(taskId));
        }

        return new TaskActivityLog
        {
            ActivityId = Guid.NewGuid(),
            TaskId = taskId,
            ActionType = NormalizeRequiredText(actionType, nameof(actionType)),
            OldValue = NormalizeOptionalText(oldValue),
            NewValue = NormalizeOptionalText(newValue),
            User = NormalizeRequiredText(user, nameof(user)),
            CreatedAt = utcNow
        };
    }

    private static string NormalizeOptionalText(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    private static string NormalizeRequiredText(string value, string parameterName)
    {
        var normalized = NormalizeOptionalText(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException($"{parameterName} cannot be empty.", parameterName);
        }

        return normalized;
    }
}
