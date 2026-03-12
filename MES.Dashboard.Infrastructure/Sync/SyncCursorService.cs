using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Models;

namespace MES.Dashboard.Infrastructure.Sync;

public sealed class SyncCursorService(DatabaseService databaseService) : ISyncCursorService
{
    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conn = await databaseService.GetConnectionAsync();
        var row = await conn.FindAsync<SyncState>(key);
        return row?.Value;
    }

    public async Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conn = await databaseService.GetConnectionAsync();
        await conn.RunInTransactionAsync(sqlConn =>
        {
            var row = sqlConn.Find<SyncState>(key);
            if (row is null)
            {
                sqlConn.Insert(new SyncState
                {
                    Key = key,
                    Value = value,
                    UpdatedAt = DateTime.UtcNow
                });
                return;
            }

            row.Value = value;
            row.UpdatedAt = DateTime.UtcNow;
            sqlConn.Update(row);
        });
    }
}
