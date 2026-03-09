using MauiApp1.Models;

namespace MauiApp1.Services;

public interface IAttachmentSyncService
{
    Task QueueAttachmentUploadAsync(TaskAttachment attachment, CancellationToken cancellationToken = default);
    Task QueueAttachmentDownloadAsync(ClientSyncAttachmentDeltaDto attachment, CancellationToken cancellationToken = default);
    Task ProcessPendingAsync(CancellationToken cancellationToken = default);
}
