using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Models;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncQueueMetricsService(
    DatabaseService databaseService,
    ISyncTelemetryService telemetryService) : ISyncQueueMetricsService
{
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conn = await databaseService.GetConnectionAsync();
        var pendingOutbox = await conn.Table<OutboxItem>().Where(x => x.Status == OutboxStatuses.Pending || x.Status == OutboxStatuses.Conflict).CountAsync();
        var pendingAttachments = await conn.Table<AttachmentQueueItem>().Where(x => x.Status == AttachmentQueueStatuses.Pending || x.Status == AttachmentQueueStatuses.Failed).CountAsync();
        var openConflicts = await conn.Table<ConflictInboxItem>().Where(x => x.Status == ConflictInboxStatuses.Open).CountAsync();
        telemetryService.RecordQueueDepths(pendingOutbox, pendingAttachments, openConflicts);
    }
}
