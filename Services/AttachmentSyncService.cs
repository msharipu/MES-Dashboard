using System.Security.Cryptography;
using System.Text.Json;
using MauiApp1;
using MauiApp1.Models;
using Microsoft.Extensions.Logging;

namespace MauiApp1.Services;

public sealed class AttachmentSyncService(
    DatabaseService databaseService,
    SyncFeatureOptions options,
    ISyncApiClient syncApiClient,
    ILogger<AttachmentSyncService> logger) : IAttachmentSyncService
{
    private readonly SyncFeatureOptions _options = options;

    public async Task QueueAttachmentUploadAsync(TaskAttachment attachment, CancellationToken cancellationToken = default)
    {
        if (!_options.SyncEnabled || !_options.AttachmentSyncEnabled)
        {
            return;
        }

        var hash = await EnsureAttachmentHashAsync(attachment, cancellationToken);
        var payload = new AttachmentQueuePayloadDto
        {
            AttachmentId = attachment.AttachmentId,
            TaskId = attachment.TaskId,
            FileName = attachment.FileName,
            MimeType = attachment.ContentType,
            SizeBytes = attachment.SizeBytes,
            ContentHashSha256 = hash,
            LocalPath = attachment.StoragePath,
            CreatedAt = attachment.CreatedAt
        };

        var conn = await databaseService.GetConnectionAsync();
        var existing = await conn.Table<AttachmentQueueItem>()
            .Where(x => x.AttachmentId == attachment.AttachmentId && x.OperationType == "Upload" && x.Status != "Processed")
            .FirstOrDefaultAsync();

        if (existing is not null)
        {
            existing.HashSha256 = hash;
            existing.LocalPath = attachment.StoragePath;
            existing.FileName = attachment.FileName;
            existing.MimeType = attachment.ContentType;
            existing.SizeBytes = attachment.SizeBytes;
            existing.PayloadJson = JsonSerializer.Serialize(payload);
            existing.Status = "Pending";
            existing.LastError = null;
            await conn.UpdateAsync(existing);
            return;
        }

        await conn.InsertAsync(new AttachmentQueueItem
        {
            QueueId = Guid.NewGuid(),
            AttachmentId = attachment.AttachmentId,
            TaskId = attachment.TaskId,
            OperationType = "Upload",
            LocalPath = attachment.StoragePath,
            PayloadJson = JsonSerializer.Serialize(payload),
            FileName = attachment.FileName,
            MimeType = attachment.ContentType,
            SizeBytes = attachment.SizeBytes,
            HashSha256 = hash,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        });
    }

    public async Task QueueAttachmentDownloadAsync(ClientSyncAttachmentDeltaDto attachment, CancellationToken cancellationToken = default)
    {
        if (!_options.SyncEnabled || !_options.AttachmentSyncEnabled)
        {
            return;
        }

        var targetPath = GetLocalAttachmentPath(attachment.AttachmentId, attachment.FileName);
        var payload = new AttachmentQueuePayloadDto
        {
            AttachmentId = attachment.AttachmentId,
            TaskId = attachment.TaskId,
            FileName = attachment.FileName,
            MimeType = attachment.MimeType,
            SizeBytes = attachment.SizeBytes,
            ContentHashSha256 = attachment.ContentHashSha256,
            LocalPath = targetPath,
            CreatedAt = attachment.CreatedAt
        };

        var conn = await databaseService.GetConnectionAsync();
        var existing = await conn.Table<AttachmentQueueItem>()
            .Where(x => x.AttachmentId == attachment.AttachmentId && x.OperationType == "Download" && x.Status != "Processed")
            .FirstOrDefaultAsync();

        if (existing is not null)
        {
            existing.LocalPath = targetPath;
            existing.FileName = attachment.FileName;
            existing.MimeType = attachment.MimeType;
            existing.SizeBytes = attachment.SizeBytes;
            existing.HashSha256 = attachment.ContentHashSha256;
            existing.PayloadJson = JsonSerializer.Serialize(payload);
            existing.Status = "Pending";
            existing.LastError = null;
            await conn.UpdateAsync(existing);
            return;
        }

        await conn.InsertAsync(new AttachmentQueueItem
        {
            QueueId = Guid.NewGuid(),
            AttachmentId = attachment.AttachmentId,
            TaskId = attachment.TaskId,
            OperationType = "Download",
            LocalPath = targetPath,
            PayloadJson = JsonSerializer.Serialize(payload),
            FileName = attachment.FileName,
            MimeType = attachment.MimeType,
            SizeBytes = attachment.SizeBytes,
            HashSha256 = attachment.ContentHashSha256,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        });
    }

    public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.SyncEnabled || !_options.AttachmentSyncEnabled || string.IsNullOrWhiteSpace(_options.SyncApiBaseUrl))
        {
            return;
        }

        var conn = await databaseService.GetConnectionAsync();
        var batchSize = Math.Max(_options.AttachmentQueueBatchSize, 1);
        var items = await conn.Table<AttachmentQueueItem>()
            .Where(x => x.Status == "Pending" || x.Status == "Failed")
            .OrderBy(x => x.CreatedAt)
            .Take(batchSize)
            .ToListAsync();

        foreach (var item in items)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (item.OperationType.Equals("Upload", StringComparison.OrdinalIgnoreCase))
                {
                    await ProcessUploadAsync(item, cancellationToken);
                }
                else if (item.OperationType.Equals("Download", StringComparison.OrdinalIgnoreCase))
                {
                    await ProcessDownloadAsync(item, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Attachment sync failed for {AttachmentId}", item.AttachmentId);
                item.Status = "Failed";
                item.LastError = ex.Message;
                item.RetryCount++;
                await conn.UpdateAsync(item);
            }
        }
    }

    private async Task ProcessUploadAsync(AttachmentQueueItem item, CancellationToken cancellationToken)
    {
        if (!File.Exists(item.LocalPath))
        {
            throw new FileNotFoundException("Attachment file not found for upload.", item.LocalPath);
        }

        var payload = DeserializePayload(item);
        var registerResponse = await syncApiClient.PostJsonAsync<AttachmentRegisterRequestDto, AttachmentRegisterResponseDto>(
            "api/v1/attachments/register",
            new AttachmentRegisterRequestDto
            {
                AttachmentId = payload.AttachmentId,
                TaskId = payload.TaskId,
                FileName = payload.FileName,
                MimeType = payload.MimeType,
                SizeBytes = payload.SizeBytes,
                ContentHashSha256 = payload.ContentHashSha256,
                CreatedAtUtc = payload.CreatedAt
            },
            cancellationToken);

        item.BytesTransferred = registerResponse.UploadedBytes;

        if (!registerResponse.IsComplete)
        {
            var chunkSize = Math.Max(_options.AttachmentChunkSizeBytes, 65536);
            await using var stream = new FileStream(item.LocalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            stream.Position = registerResponse.UploadedBytes;

            while (stream.Position < stream.Length)
            {
                var buffer = new byte[Math.Min(chunkSize, (int)(stream.Length - stream.Position))];
                var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                if (read <= 0)
                {
                    break;
                }

                var body = await syncApiClient.UploadAttachmentChunkAsync(
                    item.AttachmentId,
                    item.BytesTransferred,
                    buffer,
                    read,
                    cancellationToken);

                item.BytesTransferred = body.UploadedBytes;
                item.Status = body.IsComplete ? "Processed" : "Pending";
                item.LastError = null;
                item.ProcessedAt = body.IsComplete ? DateTime.UtcNow : null;
                await (await databaseService.GetConnectionAsync()).UpdateAsync(item);

                if (body.IsComplete)
                {
                    await MarkAttachmentSyncedAsync(payload.AttachmentId, payload.ContentHashSha256, body.ServerUpdatedAt ?? DateTime.UtcNow, cancellationToken);
                    return;
                }
            }
        }

        if (item.BytesTransferred < payload.SizeBytes)
        {
            throw new InvalidOperationException("Attachment upload ended before the server reported completion.");
        }

        await MarkAttachmentSyncedAsync(payload.AttachmentId, payload.ContentHashSha256, registerResponse.ServerUpdatedAt, cancellationToken);
        item.Status = "Processed";
        item.LastError = null;
        item.ProcessedAt = DateTime.UtcNow;
        await (await databaseService.GetConnectionAsync()).UpdateAsync(item);
    }

    private async Task ProcessDownloadAsync(AttachmentQueueItem item, CancellationToken cancellationToken)
    {
        var payload = DeserializePayload(item);
        Directory.CreateDirectory(Path.GetDirectoryName(item.LocalPath)!);

        var localLength = File.Exists(item.LocalPath) ? new FileInfo(item.LocalPath).Length : 0;
        if (localLength > payload.SizeBytes)
        {
            File.Delete(item.LocalPath);
            localLength = 0;
        }

        await using var fileStream = new FileStream(item.LocalPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        fileStream.Position = localLength;

        var chunkSize = Math.Max(_options.AttachmentChunkSizeBytes, 65536);
        while (fileStream.Length < payload.SizeBytes)
        {
            var remaining = payload.SizeBytes - fileStream.Length;
            var requestLength = (int)Math.Min(chunkSize, remaining);
            var bytes = await syncApiClient.DownloadAttachmentChunkAsync(
                item.AttachmentId,
                fileStream.Length,
                requestLength,
                cancellationToken);
            await fileStream.WriteAsync(bytes, cancellationToken);
            await fileStream.FlushAsync(cancellationToken);

            item.BytesTransferred = fileStream.Length;
            item.Status = fileStream.Length >= payload.SizeBytes ? "Processed" : "Pending";
            item.LastError = null;
            item.ProcessedAt = item.Status == "Processed" ? DateTime.UtcNow : null;
            await (await databaseService.GetConnectionAsync()).UpdateAsync(item);
        }

        var fileHash = await ComputeSha256Async(item.LocalPath, cancellationToken);
        if (!fileHash.Equals(payload.ContentHashSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Downloaded attachment checksum mismatch.");
        }

        await UpsertDownloadedAttachmentAsync(payload, cancellationToken);
    }

    private async Task<string> EnsureAttachmentHashAsync(TaskAttachment attachment, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(attachment.ContentHashSha256))
        {
            return attachment.ContentHashSha256;
        }

        attachment.ContentHashSha256 = await ComputeSha256Async(attachment.StoragePath, cancellationToken);
        return attachment.ContentHashSha256;
    }

    private async Task MarkAttachmentSyncedAsync(Guid attachmentId, string hash, DateTime serverUpdatedAt, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conn = await databaseService.GetConnectionAsync();
        var attachment = await conn.FindAsync<TaskAttachment>(attachmentId);
        if (attachment is null)
        {
            return;
        }

        attachment.ContentHashSha256 = hash;
        attachment.LastSyncedAt = DateTime.UtcNow;
        attachment.ServerUpdatedAt = serverUpdatedAt;
        await conn.UpdateAsync(attachment);
    }

    private async Task UpsertDownloadedAttachmentAsync(AttachmentQueuePayloadDto payload, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conn = await databaseService.GetConnectionAsync();
        var attachment = await conn.FindAsync<TaskAttachment>(payload.AttachmentId);
        if (attachment is null)
        {
            attachment = new TaskAttachment
            {
                AttachmentId = payload.AttachmentId,
                TaskId = payload.TaskId,
                FileName = payload.FileName,
                StoragePath = payload.LocalPath,
                ContentType = payload.MimeType,
                SizeBytes = payload.SizeBytes,
                ContentHashSha256 = payload.ContentHashSha256,
                CreatedAt = payload.CreatedAt,
                LastSyncedAt = DateTime.UtcNow,
                ServerUpdatedAt = DateTime.UtcNow
            };
            await conn.InsertAsync(attachment);
            return;
        }

        attachment.TaskId = payload.TaskId;
        attachment.FileName = payload.FileName;
        attachment.StoragePath = payload.LocalPath;
        attachment.ContentType = payload.MimeType;
        attachment.SizeBytes = payload.SizeBytes;
        attachment.ContentHashSha256 = payload.ContentHashSha256;
        attachment.LastSyncedAt = DateTime.UtcNow;
        attachment.ServerUpdatedAt = DateTime.UtcNow;
        await conn.UpdateAsync(attachment);
    }

    private static AttachmentQueuePayloadDto DeserializePayload(AttachmentQueueItem item)
    {
        return JsonSerializer.Deserialize<AttachmentQueuePayloadDto>(item.PayloadJson)
            ?? throw new InvalidOperationException($"Invalid attachment queue payload for {item.QueueId}.");
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var sha = SHA256.Create();
        var hash = await sha.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }

    private static string GetLocalAttachmentPath(Guid attachmentId, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        var folder = Path.Combine(FileSystem.AppDataDirectory, "task-attachments");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{attachmentId:N}{extension}");
    }
}
