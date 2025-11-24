using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp1
{

    public interface IMesRepository
    {
        Task<List<T>> QueryAsync<T>(string sql, IEnumerable<(string name, object? val)>? parameters,
                                    Func<IDataReader, T> map);
        Task<int> ExecuteAsync(string sql, IEnumerable<(string, object?)>? parameters);
    }

    public class OracleMesRepository : IMesRepository
    {
        private readonly string _connStr;
        public OracleMesRepository(string connStr) => _connStr = connStr;

        public async Task<List<T>> QueryAsync<T>(string sql,
            IEnumerable<(string name, object? val)>? parameters,
            Func<IDataReader, T> map)
        {
            var results = new List<T>();
            using var conn = new OracleConnection(_connStr);
            await conn.OpenAsync();

            using var cmd = new OracleCommand(sql, conn);
            if (parameters != null)
                foreach (var (name, val) in parameters)
                    cmd.Parameters.Add(new OracleParameter(name, val ?? DBNull.Value));

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) results.Add(map(reader));
            return results;
        }

        public async Task<int> ExecuteAsync(string sql, IEnumerable<(string, object?)>? parameters)
        {
            using var conn = new OracleConnection(_connStr);
            await conn.OpenAsync();
            using var cmd = new OracleCommand(sql, conn);
            if (parameters != null)
                foreach (var (name, val) in parameters)
                    cmd.Parameters.Add(new OracleParameter(name, val ?? DBNull.Value));
            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var conn = new OracleConnection(_connStr);
                await conn.OpenAsync();
                return conn.State == System.Data.ConnectionState.Open;
            }
            catch (Exception ex)
            {
                // Optionally: log ex.Message
                return false;
            }
        }
    }
}
