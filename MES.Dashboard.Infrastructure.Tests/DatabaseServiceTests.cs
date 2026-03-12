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
        Assert.Contains("SchemaVersion", tables);

        var indexes = await conn.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type = 'index';");
        Assert.Contains("IX_Outbox_Status_CreatedAt", indexes);
        Assert.Contains("IX_AttachmentQueue_AttachmentId", indexes);
        Assert.Contains("IX_ConflictInbox_TaskId", indexes);

        var version = await conn.ExecuteScalarAsync<int>("SELECT Version FROM SchemaVersion WHERE Id = 1;");
        Assert.Equal(4, version);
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

        var versionCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM SchemaVersion WHERE Id = 1;");
        Assert.Equal(1, versionCount);
    }

    [Fact]
    public async Task InitializeAsync_UpgradesLegacySchemaAndRecordsCurrentVersion()
    {
        Directory.CreateDirectory(_tempRoot);
        var dbPath = Path.Combine(_tempRoot, "mes-dashboard.db3");
        using (var legacy = new SQLite.SQLiteConnection(dbPath))
        {
            legacy.Execute(
                """
                CREATE TABLE Tasks (
                    TaskId TEXT NOT NULL PRIMARY KEY,
                    Title TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    Priority TEXT NOT NULL,
                    Owner TEXT NULL,
                    ToolId TEXT NULL,
                    LotId TEXT NULL,
                    CreatedAt TEXT NOT NULL,
                    DueDate TEXT NULL,
                    ShortRemark TEXT NULL,
                    Type TEXT NULL,
                    Category TEXT NULL,
                    Team TEXT NULL,
                    Shift TEXT NULL
                );
                """);
            legacy.Execute("CREATE TABLE TaskNotes (NoteId TEXT NOT NULL PRIMARY KEY, TaskId TEXT NOT NULL, Content TEXT NULL, CreatedBy TEXT NULL, CreatedAt TEXT NOT NULL);");
            legacy.Execute("CREATE TABLE TaskAttachments (AttachmentId TEXT NOT NULL PRIMARY KEY, TaskId TEXT NOT NULL, FileName TEXT NULL, StoragePath TEXT NULL, ContentType TEXT NULL, SizeBytes INTEGER NOT NULL DEFAULT 0, CreatedAt TEXT NOT NULL);");
            legacy.Execute("CREATE TABLE TaskActivityLog (ActivityId TEXT NOT NULL PRIMARY KEY, TaskId TEXT NOT NULL, ActionType TEXT NULL, OldValue TEXT NULL, NewValue TEXT NULL, User TEXT NULL, CreatedAt TEXT NOT NULL);");
            legacy.Execute("CREATE TABLE Outbox (OutboxId TEXT NOT NULL PRIMARY KEY, EntityType TEXT NOT NULL, EntityId TEXT NOT NULL, OperationType TEXT NOT NULL, PayloadJson TEXT NOT NULL, Status TEXT NOT NULL, RetryCount INTEGER NOT NULL DEFAULT 0, CreatedAt TEXT NOT NULL, ProcessedAt TEXT NULL);");
            legacy.Execute("CREATE TABLE SyncState (Key TEXT NOT NULL PRIMARY KEY, Value TEXT NOT NULL, UpdatedAt TEXT NOT NULL);");
            legacy.Execute("CREATE TABLE AttachmentQueue (QueueId TEXT NOT NULL PRIMARY KEY, AttachmentId TEXT NOT NULL, TaskId TEXT NOT NULL, OperationType TEXT NULL, LocalPath TEXT NULL, HashSha256 TEXT NULL, Status TEXT NOT NULL, RetryCount INTEGER NOT NULL DEFAULT 0, CreatedAt TEXT NOT NULL, ProcessedAt TEXT NULL);");
            legacy.Execute("CREATE TABLE Tombstones (TombstoneId TEXT NOT NULL PRIMARY KEY, EntityType TEXT NOT NULL, EntityId TEXT NOT NULL, DeletedAt TEXT NOT NULL);");
        }

        var sut = new DatabaseService(new TestAppDataPathProvider(_tempRoot));
        await sut.InitializeAsync();

        var conn = await sut.GetConnectionAsync();
        var version = await conn.ExecuteScalarAsync<int>("SELECT Version FROM SchemaVersion WHERE Id = 1;");
        Assert.Equal(4, version);

        var hasServerRowVersion = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM pragma_table_info('Tasks') WHERE name = 'ServerRowVersion';");
        var hasAttachmentHash = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM pragma_table_info('TaskAttachments') WHERE name = 'ContentHashSha256';");
        var hasAttachmentPayload = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM pragma_table_info('AttachmentQueue') WHERE name = 'PayloadJson';");
        var hasConflictInbox = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM sqlite_master WHERE type = 'table' AND name = 'ConflictInbox';");

        Assert.Equal(1, hasServerRowVersion);
        Assert.Equal(1, hasAttachmentHash);
        Assert.Equal(1, hasAttachmentPayload);
        Assert.Equal(1, hasConflictInbox);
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
