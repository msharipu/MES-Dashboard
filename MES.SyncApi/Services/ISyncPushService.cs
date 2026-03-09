using MES.SyncApi.Contracts;

namespace MES.SyncApi.Services;

public interface ISyncPushService
{
    Task<SyncPushResponseDto> PushTasksAsync(SyncPushRequestDto request, CancellationToken cancellationToken);
}
