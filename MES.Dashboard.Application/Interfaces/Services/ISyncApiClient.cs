using MES.Dashboard.Application.Sync.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface ISyncApiClient
{
    Task<TResponse> PostJsonAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
    Task<byte[]> PostBytesAsync<TRequest>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
    Task<AttachmentChunkUploadResponseDto> UploadAttachmentChunkAsync(Guid attachmentId, long offset, byte[] buffer, int count, CancellationToken cancellationToken = default);
    Task<byte[]> DownloadAttachmentChunkAsync(Guid attachmentId, long offset, int length, CancellationToken cancellationToken = default);
}
