using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyOracleRepository(string connectionString) : IGenealogyOracleRepository
{
    private readonly string _connectionString = connectionString;

    public async Task<List<T>> QueryAsync<T>(
        string sql,
        IEnumerable<(string name, object? value)>? parameters,
        Func<IDataReader, T> map,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException("MES Oracle connection string is not configured for the genealogy API.");
        }

        var results = new List<T>();

        await using var connection = new OracleConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new OracleCommand(sql, connection);
        if (parameters is not null)
        {
            foreach (var (name, value) in parameters)
            {
                command.Parameters.Add(new OracleParameter(name, value ?? DBNull.Value));
            }
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(map(reader));
        }

        return results;
    }
}
