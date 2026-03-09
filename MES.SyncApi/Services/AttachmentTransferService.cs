using System.Security.Cryptography;
using MES.SyncApi.Contracts;
using MES.SyncApi.Data;
using MES.SyncApi.Domain;
using MES.SyncApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.SyncApi.Services;

public sealed class AttachmentTransferService(
    SyncDbContext db,
    IOptions<SyncApiOptions> options,
    IHostEnvironment environment,
    ILogger<AttachmentTransferService> logger) : IAttachmentTransferService
{
    private readonly SyncApiOptions _options = options.Value;

    public async Task<AttachmentRegisterResponseDto> RegisterAsync(AttachmentRegisterRequestDto request, CancellationToken cancellationToken)
    {
        var taskExists = await db.Tasks.AnyAsync(x => x.TaskId == request.TaskId, cancellationToken);
        if (!taskExists)
        {
            throw new InvalidOperationException("Cannot upload attachment for a task that does not exist on the server.");
        }

        var existingAttachment = await db.Attachments.FirstOrDefaultAsync(x => x.AttachmentId == request.AttachmentId, cancellationToken);
        if (existingAttachment is not null && existingAttachment.ContentHashSha256.Equals(request.ContentHashSha256, StringComparison.OrdinalIgnoreCase))
        {
            return new AttachmentRegisterResponseDto
            {
                AttachmentId = request.AttachmentId,
                IsComplete = true,
                BlobAlreadyExists = true,
                UploadedBytes = existingAttachment.SizeBytes,
                ServerUpdatedAt = existingAttachment.UpdatedAt
            };
        }

        var blob = await db.AttachmentBlobs.FirstOrDefaultAsync(x => x.ContentHashSha256 == request.ContentHashSha256, cancellationToken);
        if (blob is not null)
        {
            await UpsertAttachmentMetadataAsync(request, blob, cancellationToken);
            await DeleteUploadSessionAsync(request.AttachmentId, cancellationToken);

            return new AttachmentRegisterResponseDto
            {
                AttachmentId = request.AttachmentId,
                IsComplete = true,
                BlobAlreadyExists = true,
                UploadedBytes = request.SizeBytes,
                ServerUpdatedAt = DateTime.UtcNow
            };
        }

        var session = await db.AttachmentUploadSessions.FirstOrDefaultAsync(x => x.AttachmentId == request.AttachmentId, cancellationToken);
        if (session is not null &&
            (!session.ContentHashSha256.Equals(request.ContentHashSha256, StringComparison.OrdinalIgnoreCase)
             || session.SizeBytes != request.SizeBytes
             || session.TaskId != request.TaskId))
        {
            if (File.Exists(session.TempPath))
            {
                File.Delete(session.TempPath);
            }

            db.AttachmentUploadSessions.Remove(session);
            await db.SaveChangesAsync(cancellationToken);
            session = null;
        }

        if (session is null)
        {
            session = new SyncAttachmentUploadSessionEntity
            {
                AttachmentId = request.AttachmentId,
                TaskId = request.TaskId,
                FileName = request.FileName,
                MimeType = request.MimeType,
                SizeBytes = request.SizeBytes,
                ContentHashSha256 = request.ContentHashSha256,
                TempPath = GetTempPath(request.AttachmentId, request.FileName),
                UploadedBytes = 0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            Directory.CreateDirectory(Path.GetDirectoryName(session.TempPath)!);
            db.AttachmentUploadSessions.Add(session);
            await db.SaveChangesAsync(cancellationToken);
        }

        return new AttachmentRegisterResponseDto
        {
            AttachmentId = request.AttachmentId,
            IsComplete = false,
            BlobAlreadyExists = false,
            UploadedBytes = session.UploadedBytes,
            ServerUpdatedAt = DateTime.UtcNow
        };
    }

    public async Task<AttachmentChunkUploadResponseDto> UploadChunkAsync(Guid attachmentId, long offset, Stream content, CancellationToken cancellationToken)
    {
        var session = await db.AttachmentUploadSessions.FirstOrDefaultAsync(x => x.AttachmentId == attachmentId, cancellationToken)
            ?? throw new InvalidOperationException("No attachment upload session exists.");

        if (offset != session.UploadedBytes)
        {
            throw new InvalidOperationException($"Upload offset mismatch. Expected {session.UploadedBytes}, received {offset}.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(session.TempPath)!);
        await using (var file = new FileStream(session.TempPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
        {
            file.Position = offset;
            await content.CopyToAsync(file, cancellationToken);
            await file.FlushAsync(cancellationToken);
            session.UploadedBytes = file.Length;
        }

        session.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        if (session.UploadedBytes < session.SizeBytes)
        {
            return new AttachmentChunkUploadResponseDto
            {
                AttachmentId = attachmentId,
                UploadedBytes = session.UploadedBytes,
                IsComplete = false
            };
        }

        var actualHash = await ComputeSha256Async(session.TempPath, cancellationToken);
        if (!actualHash.Equals(session.ContentHashSha256, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Attachment checksum mismatch for {AttachmentId}", attachmentId);
            File.Delete(session.TempPath);
            db.AttachmentUploadSessions.Remove(session);
            await db.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("Attachment checksum validation failed.");
        }

        var blob = await db.AttachmentBlobs.FirstOrDefaultAsync(x => x.ContentHashSha256 == actualHash, cancellationToken);
        if (blob is null)
        {
            blob = new SyncAttachmentBlobEntity
            {
                BlobId = Guid.NewGuid(),
                ContentHashSha256 = actualHash,
                StoragePath = GetBlobPath(actualHash, session.FileName),
                SizeBytes = session.SizeBytes,
                CreatedAt = DateTime.UtcNow
            };

            Directory.CreateDirectory(Path.GetDirectoryName(blob.StoragePath)!);
            File.Move(session.TempPath, blob.StoragePath, true);
            db.AttachmentBlobs.Add(blob);
        }
        else if (File.Exists(session.TempPath))
        {
            File.Delete(session.TempPath);
        }

        var request = new AttachmentRegisterRequestDto
        {
            AttachmentId = session.AttachmentId,
            TaskId = session.TaskId,
            FileName = session.FileName,
            MimeType = session.MimeType,
            SizeBytes = session.SizeBytes,
            ContentHashSha256 = session.ContentHashSha256,
            CreatedAtUtc = session.CreatedAt
        };

        await UpsertAttachmentMetadataAsync(request, blob, cancellationToken);
        db.AttachmentUploadSessions.Remove(session);
        await db.SaveChangesAsync(cancellationToken);

        return new AttachmentChunkUploadResponseDto
        {
            AttachmentId = attachmentId,
            UploadedBytes = session.SizeBytes,
            IsComplete = true,
            ServerUpdatedAt = DateTime.UtcNow
        };
    }

    public async Task<(Stream Stream, string MimeType, string FileName, long Length)> DownloadChunkAsync(Guid attachmentId, long offset, int length, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.AttachmentId == attachmentId, cancellationToken)
            ?? throw new InvalidOperationException("Attachment not found.");
        var blob = await db.AttachmentBlobs.AsNoTracking().FirstOrDefaultAsync(x => x.BlobId == attachment.BlobId, cancellationToken)
            ?? throw new InvalidOperationException("Attachment blob not found.");

        if (!File.Exists(blob.StoragePath))
        {
            throw new FileNotFoundException("Attachment blob file is missing.", blob.StoragePath);
        }

        var fileInfo = new FileInfo(blob.StoragePath);
        if (offset < 0 || offset > fileInfo.Length)
        {
            throw new InvalidOperationException("Invalid attachment download offset.");
        }

        var stream = new FileStream(blob.StoragePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        stream.Position = offset;
        var effectiveLength = (int)Math.Min(Math.Max(length, 1), fileInfo.Length - offset);
        var chunk = new byte[effectiveLength];
        var read = await stream.ReadAsync(chunk.AsMemory(0, effectiveLength), cancellationToken);
        stream.Dispose();

        return (new MemoryStream(chunk, 0, read, writable: false), attachment.MimeType, attachment.FileName, read);
    }

    private async Task UpsertAttachmentMetadataAsync(AttachmentRegisterRequestDto request, SyncAttachmentBlobEntity blob, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.FirstOrDefaultAsync(x => x.AttachmentId == request.AttachmentId, cancellationToken);
        if (attachment is null)
        {
            db.Attachments.Add(new SyncAttachmentEntity
            {
                AttachmentId = request.AttachmentId,
                TaskId = request.TaskId,
                FileName = request.FileName,
                MimeType = request.MimeType,
                SizeBytes = request.SizeBytes,
                ContentHashSha256 = request.ContentHashSha256,
                BlobId = blob.BlobId,
                CreatedAt = request.CreatedAtUtc,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            attachment.TaskId = request.TaskId;
            attachment.FileName = request.FileName;
            attachment.MimeType = request.MimeType;
            attachment.SizeBytes = request.SizeBytes;
            attachment.ContentHashSha256 = request.ContentHashSha256;
            attachment.BlobId = blob.BlobId;
            attachment.UpdatedAt = DateTime.UtcNow;
        }

        await RemoveAttachmentTombstoneAsync(request.AttachmentId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task DeleteUploadSessionAsync(Guid attachmentId, CancellationToken cancellationToken)
    {
        var session = await db.AttachmentUploadSessions.FirstOrDefaultAsync(x => x.AttachmentId == attachmentId, cancellationToken);
        if (session is null)
        {
            return;
        }

        if (File.Exists(session.TempPath))
        {
            File.Delete(session.TempPath);
        }

        db.AttachmentUploadSessions.Remove(session);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task RemoveAttachmentTombstoneAsync(Guid attachmentId, CancellationToken cancellationToken)
    {
        var rows = await db.Tombstones.Where(x => x.EntityType == "Attachment" && x.EntityId == attachmentId).ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return;
        }

        db.Tombstones.RemoveRange(rows);
    }

    private string GetStorageRoot()
    {
        var root = _options.AttachmentStorageRoot;
        if (Path.IsPathRooted(root))
        {
            Directory.CreateDirectory(root);
            return root;
        }

        var combined = Path.Combine(environment.ContentRootPath, root);
        Directory.CreateDirectory(combined);
        return combined;
    }

    private string GetTempPath(Guid attachmentId, string fileName)
    {
        return Path.Combine(GetStorageRoot(), "temp", $"{attachmentId:N}{Path.GetExtension(fileName)}");
    }

    private string GetBlobPath(string hash, string fileName)
    {
        return Path.Combine(GetStorageRoot(), "blobs", $"{hash}{Path.GetExtension(fileName)}");
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var sha = SHA256.Create();
        var hash = await sha.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }
}
