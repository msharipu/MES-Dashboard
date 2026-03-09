using System.Security.Cryptography;
using System.Text;
using MES.SyncApi.Contracts;
using MES.SyncApi.Domain;
using MES.SyncApi.Services;
using Microsoft.EntityFrameworkCore;

namespace MES.SyncApi.Tests;

public sealed class AttachmentTransferServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "mes-syncapi-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task RegisterAsync_DedupesWhenBlobHashAlreadyExists()
    {
        Directory.CreateDirectory(_root);
        await using var db = TestSupport.CreateInMemoryDb(nameof(RegisterAsync_DedupesWhenBlobHashAlreadyExists));
        var taskId = Guid.NewGuid();
        db.Tasks.Add(new SyncTaskEntity
        {
            TaskId = taskId,
            Title = "Task",
            Status = "backlog",
            Priority = "P2",
            Owner = "owner",
            ToolId = "TOOL-1",
            LotId = "LOT-1",
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            ShortRemark = "remark",
            Type = "Investigation",
            Category = "MES",
            Team = "MES",
            Shift = "Day",
            UpdatedAt = DateTime.UtcNow
        });

        var blobId = Guid.NewGuid();
        var hash = ComputeHash("existing-content");
        var blobPath = Path.Combine(_root, "blobs", $"{hash}.bin");
        Directory.CreateDirectory(Path.GetDirectoryName(blobPath)!);
        await File.WriteAllTextAsync(blobPath, "existing-content");
        db.AttachmentBlobs.Add(new SyncAttachmentBlobEntity
        {
            BlobId = blobId,
            ContentHashSha256 = hash,
            StoragePath = blobPath,
            SizeBytes = Encoding.UTF8.GetByteCount("existing-content"),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new AttachmentTransferService(
            db,
            TestSupport.CreateOptions(x => x.AttachmentStorageRoot = _root),
            new TestHostEnvironment(_root),
            TestSupport.CreateLogger<AttachmentTransferService>());

        var response = await service.RegisterAsync(new AttachmentRegisterRequestDto
        {
            AttachmentId = Guid.NewGuid(),
            TaskId = taskId,
            FileName = "note.txt",
            MimeType = "text/plain",
            SizeBytes = Encoding.UTF8.GetByteCount("existing-content"),
            ContentHashSha256 = hash,
            CreatedAtUtc = DateTime.UtcNow
        }, CancellationToken.None);

        Assert.True(response.IsComplete);
        Assert.True(response.BlobAlreadyExists);
        Assert.Single(db.Attachments);
    }

    [Fact]
    public async Task UploadChunkAsync_RejectsChecksumMismatch()
    {
        Directory.CreateDirectory(_root);
        await using var db = TestSupport.CreateInMemoryDb(nameof(UploadChunkAsync_RejectsChecksumMismatch));
        var taskId = Guid.NewGuid();
        db.Tasks.Add(new SyncTaskEntity
        {
            TaskId = taskId,
            Title = "Task",
            Status = "backlog",
            Priority = "P2",
            Owner = "owner",
            ToolId = "TOOL-1",
            LotId = "LOT-1",
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            ShortRemark = "remark",
            Type = "Investigation",
            Category = "MES",
            Team = "MES",
            Shift = "Day",
            UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new AttachmentTransferService(
            db,
            TestSupport.CreateOptions(x => x.AttachmentStorageRoot = _root),
            new TestHostEnvironment(_root),
            TestSupport.CreateLogger<AttachmentTransferService>());

        var attachmentId = Guid.NewGuid();
        await service.RegisterAsync(new AttachmentRegisterRequestDto
        {
            AttachmentId = attachmentId,
            TaskId = taskId,
            FileName = "bad.txt",
            MimeType = "text/plain",
            SizeBytes = 4,
            ContentHashSha256 = ComputeHash("good"),
            CreatedAtUtc = DateTime.UtcNow
        }, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await service.UploadChunkAsync(attachmentId, 0, new MemoryStream(Encoding.UTF8.GetBytes("bad!")), CancellationToken.None);
        });
    }

    [Fact]
    public async Task Schema_CanInitializeCurrentModel_OnRelationalDatabase()
    {
        var sqlitePath = Path.Combine(_root, "schema.db");
        Directory.CreateDirectory(_root);
        var connectionString = $"Data Source={sqlitePath}";
        var builder = new DbContextOptionsBuilder<MES.SyncApi.Data.SyncDbContext>()
            .UseSqlite(connectionString);
        await using var db = new MES.SyncApi.Data.SyncDbContext(builder.Options);

        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();

        Assert.True(await db.Database.CanConnectAsync());
        Assert.NotNull(db.Model.FindEntityType(typeof(SyncTaskEntity)));
        Assert.NotNull(db.Model.FindEntityType(typeof(SyncAttachmentEntity)));
        Assert.NotNull(db.Model.FindEntityType(typeof(SyncAttachmentBlobEntity)));
    }

    private static string ComputeHash(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(bytes));
    }

    public void Dispose()
    {
        if (!Directory.Exists(_root))
        {
            return;
        }

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // SQLite can keep the file briefly after test completion on Windows.
        }
        catch (UnauthorizedAccessException)
        {
            // Best-effort cleanup only.
        }
    }
}
