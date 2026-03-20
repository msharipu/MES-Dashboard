namespace MES.Dashboard.Application.Sync.Contracts;

public static class SyncEntityTypes
{
    public const string Task = "Task";
    public const string Attachment = "Attachment";
}

public static class SyncOperationTypes
{
    public const string Create = "Create";
    public const string Update = "Update";
    public const string Delete = "Delete";
}

public static class OutboxStatuses
{
    public const string Pending = "Pending";
    public const string Processed = "Processed";
    public const string Failed = "Failed";
    public const string Conflict = "Conflict";
}

public static class ConflictInboxStatuses
{
    public const string Open = "Open";
    public const string ResolvedKeepMine = "ResolvedKeepMine";
    public const string ResolvedAcceptServer = "ResolvedAcceptServer";
}

public static class AttachmentQueueStatuses
{
    public const string Pending = "Pending";
    public const string Failed = "Failed";
    public const string Processed = "Processed";
}

public static class AttachmentQueueOperationTypes
{
    public const string Upload = "Upload";
    public const string Download = "Download";
}

public static class SyncOperationOutcomes
{
    public const string Applied = "Applied";
    public const string Conflict = "Conflict";
    public const string Rejected = "Rejected";
}
