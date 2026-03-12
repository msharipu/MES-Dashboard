namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncQueueMetricsService
{
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
