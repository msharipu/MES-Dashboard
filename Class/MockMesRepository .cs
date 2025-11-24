using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp1
{
    public class MockMesRepository : IMesRepository
    {
        private readonly Random _rnd = new();

        public Task<int> ExecuteAsync(string sql, IEnumerable<(string, object?)>? parameters)
            => Task.FromResult(0);

        public Task<List<T>> QueryAsync<T>(
            string sql,
            IEnumerable<(string name, object? val)>? parameters,
            Func<IDataReader, T> map)
        {
            // Simulate mock CEIS logs if caller matches CEIS_LOG query
            if (sql.Contains("CEIS_LOG", StringComparison.OrdinalIgnoreCase))
            {
                var now = DateTime.Now;
                var list = new List<T>();

                var statuses = new[] { "Info", "Warning", "Error" };
                var events = new[] { "UnloadReady", "LoadRequest", "StartLot", "EndLot", "Alarm", "RecipeCheck" };
                var tools = new[] { "ETCH201", "CVD102", "CMP301", "LITHO401", "MET502" };
                var lots = new[] { "A20251009001", "A20251009002", "A20251009003" };

                for (int i = 0; i < 60; i++)
                {
                    var ts = now.AddMinutes(-_rnd.Next(0, 240));
                    var status = statuses[_rnd.Next(statuses.Length)];
                    var ev = events[_rnd.Next(events.Length)];
                    var tool = tools[_rnd.Next(tools.Length)];
                    var lot = lots[_rnd.Next(lots.Length)];

                    var log = new CeisLogRow
                    {
                        Timestamp = ts,
                        ToolId = tool,
                        PortId = $"P{_rnd.Next(1, 4):00}",
                        LotId = lot,
                        EventType = ev,
                        Message = status == "Error"
                            ? $"{ev} failed at port {_rnd.Next(1, 4)} — check sensor"
                            : $"{ev} event executed successfully",
                        Status = status,
                        HostCommand = $"CMD_{ev.ToUpper()}",
                        DurationSec = Math.Round(_rnd.NextDouble() * 5, 2),
                        OperatorId = status == "Error" ? "AUTOHOST" : "OP_JAMES"
                    };

                    // Fake a DataReader conversion to T via map
                    list.Add(map(new MockReader(log)));
                }

                return Task.FromResult(list);
            }

            return Task.FromResult(new List<T>());
        }

        // Minimal fake IDataReader implementation
        private class MockReader : IDataReader
        {
            private readonly CeisLogRow _log;
            private int _index = -1;

            public MockReader(CeisLogRow log) => _log = log;

            public bool Read() => ++_index == 0;
            public bool NextResult() => false;
            public void Close() { }
            public int Depth => 0;
            public bool IsClosed => false;
            public int RecordsAffected => 1;
            public void Dispose() { }

            public int FieldCount => 10;

            public object GetValue(int i) => i switch
            {
                0 => _log.Timestamp,
                1 => _log.ToolId,
                2 => _log.PortId ?? (object)DBNull.Value,
                3 => _log.LotId ?? (object)DBNull.Value,
                4 => _log.EventType ?? (object)DBNull.Value,
                5 => _log.Message ?? (object)DBNull.Value,
                6 => _log.Status ?? (object)DBNull.Value,
                7 => _log.HostCommand ?? (object)DBNull.Value,
                8 => _log.DurationSec ?? (object)DBNull.Value,
                9 => _log.OperatorId ?? (object)DBNull.Value,
                _ => DBNull.Value
            };

            public bool IsDBNull(int i) => GetValue(i) == DBNull.Value;
            public string GetName(int i) => $"COL{i}";
            public int GetOrdinal(string name) => 0;

            public string GetString(int i) => GetValue(i)?.ToString() ?? "";
            public DateTime GetDateTime(int i) => (DateTime)GetValue(i);
            public int GetInt32(int i) => Convert.ToInt32(GetValue(i));
            public double GetDouble(int i) => Convert.ToDouble(GetValue(i));

            // Unused members
            public bool GetBoolean(int i) => false;
            public byte GetByte(int i) => 0;
            public long GetBytes(int i, long fieldOffset, byte[]? buffer, int bufferoffset, int length) => 0;
            public char GetChar(int i) => ' ';
            public long GetChars(int i, long fieldoffset, char[]? buffer, int bufferoffset, int length) => 0;
            public IDataReader GetData(int i) => this;
            public string GetDataTypeName(int i) => "string";
            public Type GetFieldType(int i) => typeof(string);
            public decimal GetDecimal(int i) => 0;
            public float GetFloat(int i) => 0;
            public Guid GetGuid(int i) => Guid.Empty;
            public short GetInt16(int i) => 0;
            public long GetInt64(int i) => 0;

            public DataTable? GetSchemaTable()
            {
                throw new NotImplementedException();
            }

            public int GetValues(object[] values)
            {
                throw new NotImplementedException();
            }

            public object this[int i] => GetValue(i);
            public object this[string name] => GetValue(0);
        }
    }
}
