using System.Data;

namespace MES.SyncApi.Services.Genealogy;

public interface IGenealogyOracleRepository
{
    Task<List<T>> QueryAsync<T>(
        string sql,
        IEnumerable<(string name, object? value)>? parameters,
        Func<IDataReader, T> map,
        CancellationToken cancellationToken);
}
