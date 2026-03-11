using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Models;

namespace MES.Dashboard.Infrastructure.Tests;

public sealed class DatabaseServiceTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "mes-dashboard-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task InitializeAsync_CreatesExpectedTablesAndIndexes()
    {
        Directory.CreateDirectory(_tempRoot);
        var sut = new DatabaseService(new TestAppDataPathProvider(_tempRoot));

        await sut.InitializeAsync();
        var conn = await sut.GetConnectionAsync();

        var tables = await conn.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type = 'table';");

        Assert.Contains("Tasks", tables);
        Assert.Contains("TaskAttachments", tables);
        Assert.Contains("Outbox", tables);
        Assert.Contains("SyncState", tables);
        Assert.Contains("AttachmentQueue", tables);
        Assert.Contains("Tombstones", tables);
        Assert.Contains("ConflictInbox", tables);

        var indexes = await conn.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type = 'index';");
        Assert.Contains("IX_Outbox_Status_CreatedAt", indexes);
        Assert.Contains("IX_AttachmentQueue_AttachmentId", indexes);
        Assert.Contains("IX_ConflictInbox_TaskId", indexes);
    }

    [Fact]
    public async Task InitializeAsync_IsIdempotent()
    {
        Directory.CreateDirectory(_tempRoot);
        var sut = new DatabaseService(new TestAppDataPathProvider(_tempRoot));

        await sut.InitializeAsync();
        await sut.InitializeAsync();

        var conn = await sut.GetConnectionAsync();
        var count = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM sqlite_master WHERE type = 'table' AND name = 'Tasks';");
        Assert.Equal(1, count);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
