namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncPushProcessor
{
    Task ProcessPendingAsync(CancellationToken cancellationToken = default);
}
