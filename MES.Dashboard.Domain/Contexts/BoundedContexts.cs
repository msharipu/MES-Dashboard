namespace MES.Dashboard.Domain.Contexts;

public static class BoundedContexts
{
    public static readonly BoundedContext TaskCollaboration = new(
        "Task Collaboration",
        "Manage collaborative task work items, notes, attachments, activity, and board workflow.",
        ["Task", "TaskNote", "TaskAttachment", "TaskActivityLog"]);

    public static readonly BoundedContext Synchronization = new(
        "Synchronization",
        "Move local changes to and from the server while preserving offline-first behavior.",
        ["OutboxEntry", "ConflictInboxEntry", "SyncCursor", "Pull Delta", "Push Delta"]);

    public static readonly BoundedContext AttachmentTransfer = new(
        "Attachment Transfer",
        "Manage file transfer, integrity, and upload/download state separate from task metadata.",
        ["AttachmentQueueItem", "UploadSession", "Blob", "Checksum"]);

    public static readonly BoundedContext OperationalDashboard = new(
        "Operational Dashboard",
        "Support read-oriented MES operational screens such as WIP, tool utilization, and logs.",
        ["WIP Row", "Tool Utilization Row", "CEIS Log", "CEIS Message Log"]);

    public static readonly BoundedContext Genealogy = new(
        "Genealogy",
        "Trace lot ancestry, enrichment, and export with server-side traversal orchestration.",
        ["Lot Snapshot", "Genealogy Node", "Parent Candidate", "Traversal Result"]);

    public static readonly BoundedContext IdentityAndAccess = new(
        "Identity and Access",
        "Handle authentication, authorization, token acquisition, and client secret handling.",
        ["Bearer Token", "Scope", "Claims", "Client Secret"]);

    public static IReadOnlyList<BoundedContext> All { get; } =
    [
        TaskCollaboration,
        Synchronization,
        AttachmentTransfer,
        OperationalDashboard,
        Genealogy,
        IdentityAndAccess
    ];
}
