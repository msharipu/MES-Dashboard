using System.Data;

namespace MES.Dashboard.Application.Interfaces.Repositories;

public interface IMesRepository
{
    Task<List<T>> QueryAsync<T>(string sql, IEnumerable<(string name, object? val)>? parameters, Func<IDataReader, T> map);
    Task<int> ExecuteAsync(string sql, IEnumerable<(string, object?)>? parameters);
}
