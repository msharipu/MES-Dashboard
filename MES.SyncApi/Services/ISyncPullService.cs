using MES.SyncApi.Contracts;

namespace MES.SyncApi.Services;

public interface ISyncPullService
{
    Task<SyncPullResponseDto> PullTasksAsync(SyncPullRequestDto request, CancellationToken cancellationToken);
}
