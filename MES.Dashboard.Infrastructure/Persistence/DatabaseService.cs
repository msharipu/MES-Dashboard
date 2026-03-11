using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Infrastructure.Persistence.Models;
using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence;

public sealed class DatabaseService(IAppDataPathProvider appDataPathProvider)
{
    private readonly string _dbPath = Path.Combine(appDataPathProvider.AppDataDirectory, "mes-dashboard.db3");
    private SQLiteAsyncConnection? _connection;
    private readonly SemaphoreSlim _initGate = new(1, 1);

    public async Task InitializeAsync()
    {
        if (_connection is not null)
        {
            return;
        }

        await _initGate.WaitAsync();
        try
        {
            if (_connection is not null)
            {
                return;
            }

            _connection = new SQLiteAsyncConnection(_dbPath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            await _connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
            await _connection.CreateTableAsync<TaskItem>();
            await _connection.CreateTableAsync<TaskNote>();
            await _connection.CreateTableAsync<TaskAttachment>();
            await _connection.CreateTableAsync<TaskActivityLog>();
            await _connection.CreateTableAsync<OutboxItem>();
            await _connection.CreateTableAsync<SyncState>();
            await _connection.CreateTableAsync<AttachmentQueueItem>();
            await _connection.CreateTableAsync<Tombstone>();
            await _connection.CreateTableAsync<ConflictInboxItem>();
            await TryAddColumnAsync("Tasks", "ServerRowVersion", "TEXT NOT NULL DEFAULT ''");
            await TryAddColumnAsync("TaskAttachments", "ContentHashSha256", "TEXT NOT NULL DEFAULT ''");
            await TryAddColumnAsync("TaskAttachments", "LastSyncedAt", "TEXT NULL");
            await TryAddColumnAsync("TaskAttachments", "ServerUpdatedAt", "TEXT NULL");
            await TryAddColumnAsync("AttachmentQueue", "PayloadJson", "TEXT NOT NULL DEFAULT ''");
            await TryAddColumnAsync("AttachmentQueue", "FileName", "TEXT NOT NULL DEFAULT ''");
            await TryAddColumnAsync("AttachmentQueue", "MimeType", "TEXT NOT NULL DEFAULT ''");
            await TryAddColumnAsync("AttachmentQueue", "SizeBytes", "INTEGER NOT NULL DEFAULT 0");
            await TryAddColumnAsync("AttachmentQueue", "BytesTransferred", "INTEGER NOT NULL DEFAULT 0");
            await TryAddColumnAsync("AttachmentQueue", "LastError", "TEXT NULL");

            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_TaskNotes_TaskId ON TaskNotes(TaskId);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_TaskAttachments_TaskId ON TaskAttachments(TaskId);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_TaskAttachments_Hash ON TaskAttachments(ContentHashSha256);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_TaskActivity_TaskId ON TaskActivityLog(TaskId);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Outbox_Status_CreatedAt ON Outbox(Status, CreatedAt);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Outbox_Entity ON Outbox(EntityType, EntityId);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_AttachmentQueue_Status_CreatedAt ON AttachmentQueue(Status, CreatedAt);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_AttachmentQueue_AttachmentId ON AttachmentQueue(AttachmentId);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Tombstones_Entity ON Tombstones(EntityType, EntityId);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_ConflictInbox_Status_CreatedAt ON ConflictInbox(Status, CreatedAt);");
            await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_ConflictInbox_TaskId ON ConflictInbox(TaskId);");
        }
        finally
        {
            _initGate.Release();
        }
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        await InitializeAsync();
        return _connection!;
    }

    private async Task TryAddColumnAsync(string tableName, string columnName, string sqlTypeDefinition)
    {
        try
        {
            await _connection!.ExecuteAsync($"ALTER TABLE {tableName} ADD COLUMN {columnName} {sqlTypeDefinition};");
        }
        catch (SQLiteException ex) when (ex.Result == SQLite3.Result.Error && ex.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase))
        {
        }
    }
}
