using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Infrastructure.Persistence.Migrations;
using MES.Dashboard.Infrastructure.Persistence.Models;
using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence;

public sealed class DatabaseService(IAppDataPathProvider appDataPathProvider)
{
    private const int CurrentSchemaVersion = 4;

    private readonly string _dbPath = Path.Combine(appDataPathProvider.AppDataDirectory, "mes-dashboard.db3");
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    private static readonly IReadOnlyList<SqliteMigration> Migrations =
    [
        new SqliteMigration(1, "Initial task and sync schema", ApplyVersion1Async),
        new SqliteMigration(2, "Add row version and attachment sync columns", ApplyVersion2Async),
        new SqliteMigration(3, "Add attachment queue payload and progress columns", ApplyVersion3Async),
        new SqliteMigration(4, "Add conflict inbox", ApplyVersion4Async)
    ];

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

            _connection = new SQLiteAsyncConnection(
                _dbPath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            await _connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
            await EnsureSchemaVersionTableAsync(_connection);

            var currentVersion = await GetSchemaVersionAsync(_connection);
            if (currentVersion == 0)
            {
                currentVersion = await InferLegacySchemaVersionAsync(_connection);
                if (currentVersion > 0)
                {
                    await SetSchemaVersionAsync(_connection, currentVersion);
                }
            }

            foreach (var migration in Migrations.Where(x => x.Version > currentVersion).OrderBy(x => x.Version))
            {
                await migration.ApplyAsync(_connection, CancellationToken.None);
                await SetSchemaVersionAsync(_connection, migration.Version);
            }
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

    private static async Task EnsureSchemaVersionTableAsync(SQLiteAsyncConnection connection)
    {
        await connection.ExecuteAsync(
            """
            CREATE TABLE IF NOT EXISTS SchemaVersion (
                Id INTEGER NOT NULL PRIMARY KEY,
                Version INTEGER NOT NULL,
                UpdatedAtUtc TEXT NOT NULL
            );
            """);
    }

    private static async Task<int> GetSchemaVersionAsync(SQLiteAsyncConnection connection)
    {
        var row = await connection.FindAsync<SchemaVersion>(1);
        return row?.Version ?? 0;
    }

    private static async Task SetSchemaVersionAsync(SQLiteAsyncConnection connection, int version)
    {
        var row = await connection.FindAsync<SchemaVersion>(1);
        if (row is null)
        {
            await connection.InsertAsync(new SchemaVersion
            {
                Id = 1,
                Version = version,
                UpdatedAtUtc = DateTime.UtcNow
            });
            return;
        }

        row.Version = version;
        row.UpdatedAtUtc = DateTime.UtcNow;
        await connection.UpdateAsync(row);
    }

    private static async Task<int> InferLegacySchemaVersionAsync(SQLiteAsyncConnection connection)
    {
        if (!await TableExistsAsync(connection, "Tasks"))
        {
            return 0;
        }

        var hasConflictInbox = await TableExistsAsync(connection, "ConflictInbox");
        var hasRowVersion = await ColumnExistsAsync(connection, "Tasks", "ServerRowVersion");
        var hasAttachmentSyncColumns =
            await ColumnExistsAsync(connection, "TaskAttachments", "ContentHashSha256")
            && await ColumnExistsAsync(connection, "TaskAttachments", "LastSyncedAt")
            && await ColumnExistsAsync(connection, "TaskAttachments", "ServerUpdatedAt");
        var hasAttachmentQueuePayloadColumns =
            await ColumnExistsAsync(connection, "AttachmentQueue", "PayloadJson")
            && await ColumnExistsAsync(connection, "AttachmentQueue", "FileName")
            && await ColumnExistsAsync(connection, "AttachmentQueue", "MimeType")
            && await ColumnExistsAsync(connection, "AttachmentQueue", "SizeBytes")
            && await ColumnExistsAsync(connection, "AttachmentQueue", "BytesTransferred")
            && await ColumnExistsAsync(connection, "AttachmentQueue", "LastError");

        if (hasConflictInbox)
        {
            return CurrentSchemaVersion;
        }

        if (hasRowVersion && hasAttachmentSyncColumns && hasAttachmentQueuePayloadColumns)
        {
            return 3;
        }

        if (hasRowVersion && hasAttachmentSyncColumns)
        {
            return 2;
        }

        return 1;
    }

    private static async Task<bool> TableExistsAsync(SQLiteAsyncConnection connection, string tableName)
    {
        var count = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM sqlite_master WHERE type = 'table' AND name = ?;",
            tableName);
        return count > 0;
    }

    private static async Task<bool> ColumnExistsAsync(SQLiteAsyncConnection connection, string tableName, string columnName)
    {
        var columns = await connection.QueryAsync<TableColumnInfo>($"PRAGMA table_info({tableName});");
        return columns.Any(x => string.Equals(x.Name, columnName, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task AddColumnIfMissingAsync(SQLiteAsyncConnection connection, string tableName, string columnName, string sqlTypeDefinition)
    {
        if (await ColumnExistsAsync(connection, tableName, columnName))
        {
            return;
        }

        await connection.ExecuteAsync($"ALTER TABLE {tableName} ADD COLUMN {columnName} {sqlTypeDefinition};");
    }

    private static Task ApplyVersion1Async(SQLiteAsyncConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return connection.RunInTransactionAsync(sqlConn =>
        {
            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS Tasks (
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

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS TaskNotes (
                    NoteId TEXT NOT NULL PRIMARY KEY,
                    TaskId TEXT NOT NULL,
                    Content TEXT NULL,
                    CreatedBy TEXT NULL,
                    CreatedAt TEXT NOT NULL
                );
                """);

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS TaskAttachments (
                    AttachmentId TEXT NOT NULL PRIMARY KEY,
                    TaskId TEXT NOT NULL,
                    FileName TEXT NULL,
                    StoragePath TEXT NULL,
                    ContentType TEXT NULL,
                    SizeBytes INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL
                );
                """);

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS TaskActivityLog (
                    ActivityId TEXT NOT NULL PRIMARY KEY,
                    TaskId TEXT NOT NULL,
                    ActionType TEXT NULL,
                    OldValue TEXT NULL,
                    NewValue TEXT NULL,
                    User TEXT NULL,
                    CreatedAt TEXT NOT NULL
                );
                """);

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS Outbox (
                    OutboxId TEXT NOT NULL PRIMARY KEY,
                    EntityType TEXT NOT NULL,
                    EntityId TEXT NOT NULL,
                    OperationType TEXT NOT NULL,
                    PayloadJson TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    RetryCount INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    ProcessedAt TEXT NULL
                );
                """);

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS SyncState (
                    Key TEXT NOT NULL PRIMARY KEY,
                    Value TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                );
                """);

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS AttachmentQueue (
                    QueueId TEXT NOT NULL PRIMARY KEY,
                    AttachmentId TEXT NOT NULL,
                    TaskId TEXT NOT NULL,
                    OperationType TEXT NULL,
                    LocalPath TEXT NULL,
                    HashSha256 TEXT NULL,
                    Status TEXT NOT NULL,
                    RetryCount INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    ProcessedAt TEXT NULL
                );
                """);

            sqlConn.Execute(
                """
                CREATE TABLE IF NOT EXISTS Tombstones (
                    TombstoneId TEXT NOT NULL PRIMARY KEY,
                    EntityType TEXT NOT NULL,
                    EntityId TEXT NOT NULL,
                    DeletedAt TEXT NOT NULL
                );
                """);

            CreateCommonIndexes(sqlConn);
        });
    }

    private static async Task ApplyVersion2Async(SQLiteAsyncConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AddColumnIfMissingAsync(connection, "Tasks", "ServerRowVersion", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync(connection, "TaskAttachments", "ContentHashSha256", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync(connection, "TaskAttachments", "LastSyncedAt", "TEXT NULL");
        await AddColumnIfMissingAsync(connection, "TaskAttachments", "ServerUpdatedAt", "TEXT NULL");
        await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_TaskAttachments_Hash ON TaskAttachments(ContentHashSha256);");
    }

    private static async Task ApplyVersion3Async(SQLiteAsyncConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await AddColumnIfMissingAsync(connection, "AttachmentQueue", "PayloadJson", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync(connection, "AttachmentQueue", "FileName", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync(connection, "AttachmentQueue", "MimeType", "TEXT NOT NULL DEFAULT ''");
        await AddColumnIfMissingAsync(connection, "AttachmentQueue", "SizeBytes", "INTEGER NOT NULL DEFAULT 0");
        await AddColumnIfMissingAsync(connection, "AttachmentQueue", "BytesTransferred", "INTEGER NOT NULL DEFAULT 0");
        await AddColumnIfMissingAsync(connection, "AttachmentQueue", "LastError", "TEXT NULL");
    }

    private static async Task ApplyVersion4Async(SQLiteAsyncConnection connection, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await connection.CreateTableAsync<ConflictInboxItem>();
        await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_ConflictInbox_Status_CreatedAt ON ConflictInbox(Status, CreatedAt);");
        await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_ConflictInbox_TaskId ON ConflictInbox(TaskId);");
    }

    private static void CreateCommonIndexes(SQLiteConnection sqlConn)
    {
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_TaskNotes_TaskId ON TaskNotes(TaskId);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_TaskAttachments_TaskId ON TaskAttachments(TaskId);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_TaskActivity_TaskId ON TaskActivityLog(TaskId);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_Outbox_Status_CreatedAt ON Outbox(Status, CreatedAt);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_Outbox_Entity ON Outbox(EntityType, EntityId);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_AttachmentQueue_Status_CreatedAt ON AttachmentQueue(Status, CreatedAt);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_AttachmentQueue_AttachmentId ON AttachmentQueue(AttachmentId);");
        sqlConn.Execute("CREATE INDEX IF NOT EXISTS IX_Tombstones_Entity ON Tombstones(EntityType, EntityId);");
    }

    private sealed class TableColumnInfo
    {
        public string Name { get; set; } = string.Empty;
    }
}
