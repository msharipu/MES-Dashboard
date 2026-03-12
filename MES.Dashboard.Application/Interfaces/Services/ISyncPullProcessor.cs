namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncPullProcessor
{
    Task PullAndApplyAsync(CancellationToken cancellationToken = default);
}
