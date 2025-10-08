using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading.Tasks;


namespace MauiApp1
{
    public class MesOracleService
    {
        private readonly string _connStr;
        public MesOracleService(string connStr)
        {
            _connStr = connStr;
        }

        public List<LotInfo> GetRecentLots()
        {
            var result = new List<LotInfo>();
            using var conn = new OracleConnection(_connStr);
            conn.Open();

            using var cmd = new OracleCommand("SELECT * FROM MWIPLOTSTS", conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                result.Add(new LotInfo
                {
                    LotId = reader["LOT_ID"].ToString()
                    //Status = reader["STATUS"].ToString(),
                    //Step = reader["STEP"].ToString()
                });
            }
            return result;
        }

        public async Task<List<LotInfo>> GetRecentLotsAsync()
        {
            var result = new List<LotInfo>();
            using var conn = new OracleConnection(_connStr);
            await conn.OpenAsync();

            using var cmd = new OracleCommand("SELECT * FROM mwiplotsts WHERE ROWNUM <= 10", conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                result.Add(new LotInfo
                {
                    LotId = reader["LOT_ID"].ToString()
                    //Status = reader["STATUS"].ToString(),
                    //Step = reader["STEP"].ToString()
                });
            }
            return result;

        }

        /// <summary>
        /// Use to test DB connection using connectoin string initialized
        /// </summary>
        /// <returns></returns>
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

        public async Task<List<ToolStatus>> GetLiveToolStatusAsync()
        {
            // Simulate a real async DB/API call with Task.Delay
            await Task.Delay(300);

            var tools = new[] { "T101", "T102", "T103", "T104", "T105" };
            var statuses = new[] { "Running", "Idle", "Down" };
            var rand = new Random();

            return tools.Select(t => new ToolStatus
            {
                ToolId = t,
                Status = statuses[rand.Next(statuses.Length)],
                LastUpdate = DateTime.Now
            }).ToList();
        }

        public async Task<List<ToolStatus>> GetLiveToolStatusFromDbAsync()
        {
            var result = new List<ToolStatus>();
            using var conn = new OracleConnection(_connStr);
            await conn.OpenAsync();

            using var cmd = new OracleCommand(
                @"SELECT RES_ID, RES_TYPE, LAST_UPDATE 
          FROM mrasresdef", conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                result.Add(new ToolStatus
                {
                    ToolId = reader["TOOL_ID"].ToString(),
                    Status = reader["STATUS"].ToString(),
                    LastUpdate = Convert.ToDateTime(reader["LAST_UPDATE"])
                });
            }
            return result;
        }


    }

    public class LotInfo
    {
        public string LotId { get; set; }
        public string Status { get; set; }
        public string Step { get; set; }
    }

    public class ToolStatus
    {
        public string ToolId { get; set; }
        public string Status { get; set; } // "Running", "Idle", "Down"
        public DateTime LastUpdate { get; set; }
    }

    //public class MesTool
    //{
    //    public string RES_TYPE { get; set; }
    //    public string RES_ID { get; set; }
    //    public string RES_DESC { get; set; }
    //    public string AREA_ID { get; set; }
    //    public string RES_PRI_STS { get; set; }
    //    public string LAST_START_TIME { get; set; }
    //    public string LAST_END_TIME { get; set; }
    //    public string LAST_DOWN_TIME { get; set; }
    //    public string RES_SHORT_DESC { get; set; }
    //}

}
