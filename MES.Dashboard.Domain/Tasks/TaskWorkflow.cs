namespace MES.Dashboard.Domain.Tasks;

public static class TaskWorkflow
{
    public const string Backlog = "backlog";
    public const string InProgress = "inprogress";
    public const string Waiting = "waiting";
    public const string Done = "done";

    public const string PriorityP0 = "P0";
    public const string PriorityP1 = "P1";
    public const string PriorityP2 = "P2";
    public const string PriorityP3 = "P3";

    public static string NormalizeStatus(string? status) =>
        NormalizeWithDefault(status, Backlog).ToLowerInvariant();

    public static string NormalizePriority(string? priority) =>
        NormalizeWithDefault(priority, PriorityP2).ToUpperInvariant();

    public static bool IsCompleted(string? status) =>
        string.Equals(NormalizeStatus(status), Done, StringComparison.OrdinalIgnoreCase);

    public static bool IsUnassigned(string? owner) =>
        string.IsNullOrWhiteSpace(owner);

    private static string NormalizeWithDefault(string? value, string defaultValue)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? defaultValue : normalized;
    }
}
