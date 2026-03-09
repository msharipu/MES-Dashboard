using MES.SyncApi.Contracts;

namespace MES.SyncApi.Services;

public interface IAttachmentTransferService
{
    Task<AttachmentRegisterResponseDto> RegisterAsync(AttachmentRegisterRequestDto request, CancellationToken cancellationToken);
    Task<AttachmentChunkUploadResponseDto> UploadChunkAsync(Guid attachmentId, long offset, Stream content, CancellationToken cancellationToken);
    Task<(Stream Stream, string MimeType, string FileName, long Length)> DownloadChunkAsync(Guid attachmentId, long offset, int length, CancellationToken cancellationToken);
}
