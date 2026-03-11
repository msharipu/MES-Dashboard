using MES.Dashboard.Application.Sync.Contracts;
using DashboardTaskAttachment = MES.Dashboard.Domain.Tasks.TaskAttachment;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface IAttachmentSyncService
{
    Task QueueAttachmentUploadAsync(DashboardTaskAttachment attachment, CancellationToken cancellationToken = default);
    Task QueueAttachmentDownloadAsync(ClientSyncAttachmentDeltaDto attachment, CancellationToken cancellationToken = default);
    Task ProcessPendingAsync(CancellationToken cancellationToken = default);
}
