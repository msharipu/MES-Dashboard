using Oracle.ManagedDataAccess.Client;
using System.Data;
using MES.Dashboard.Application.Interfaces.Repositories;

namespace MES.Dashboard.Infrastructure.Oracle;

public sealed class OracleMesRepository(string connectionString) : IMesRepository
{
    private readonly string _connectionString = connectionString;

    public async Task<List<T>> QueryAsync<T>(
        string sql,
        IEnumerable<(string name, object? val)>? parameters,
        Func<IDataReader, T> map)
    {
        var results = new List<T>();
        await using var conn = new OracleConnection(_connectionString);
        await conn.OpenAsync();

        await using var cmd = new OracleCommand(sql, conn);
        if (parameters is not null)
        {
            foreach (var (name, val) in parameters)
            {
                cmd.Parameters.Add(new OracleParameter(name, val ?? DBNull.Value));
            }
        }

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(map(reader));
        }

        return results;
    }

    public async Task<int> ExecuteAsync(string sql, IEnumerable<(string, object?)>? parameters)
    {
        await using var conn = new OracleConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new OracleCommand(sql, conn);
        if (parameters is not null)
        {
            foreach (var (name, val) in parameters)
            {
                cmd.Parameters.Add(new OracleParameter(name, val ?? DBNull.Value));
            }
        }

        return await cmd.ExecuteNonQueryAsync();
    }
}
