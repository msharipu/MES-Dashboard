using SQLite;

namespace MES.Dashboard.Infrastructure.Persistence.Migrations;

internal sealed class SqliteMigration(
    int version,
    string name,
    Func<SQLiteAsyncConnection, CancellationToken, Task> applyAsync)
{
    public int Version { get; } = version;
    public string Name { get; } = name;
    public Func<SQLiteAsyncConnection, CancellationToken, Task> ApplyAsync { get; } = applyAsync;
}
