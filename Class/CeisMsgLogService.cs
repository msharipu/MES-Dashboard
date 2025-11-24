using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp1
{
    public class CeisMsgLogService
    {
        private readonly IMesRepository _repo;
        private readonly bool _useDummy = true; // flip to false for real DB

        public CeisMsgLogService(IMesRepository repo)
        {
            _repo = repo;
        }

        public async Task<List<CeisMsgLog>> GetLogsAsync(DateTime from, DateTime to, string? toolId = null, string? service = null)
        {
            if (_useDummy)
                return await Task.FromResult(GetDummyLogs());

            string sql = @"
                SELECT RES_ID, TRAN_TIME, SEQ_NUM, SYSTEM_NODE, SERVER_NAME, SUBNO, 
                       SERVICE_NAME, FACTORY, LOT_ID, MSG_ID, MSG_TYPE, MSG_TEXT, 
                       MSG_CMF_1, MSG_CMF_2, MSG_CMF_3, MSG_CMF_4, MSG_CMF_5, 
                       MSG_CMF_6, MSG_CMF_7, MSG_CMF_8, MSG_CMF_9, MSG_CMF_10, 
                       CREATE_USER_ID, CREATE_TIME, UPDATE_USER_ID, UPDATE_TIME
                FROM CEISMSGLOG
                WHERE TRAN_TIME BETWEEN :from AND :to
                  AND (:toolId IS NULL OR RES_ID = :toolId)
                  AND (:service IS NULL OR SERVICE_NAME = :service)
                ORDER BY TRAN_TIME DESC";

            var parameters = new (string, object?)[] {
                (":from", from.ToString("yyyyMMddHHmmss")),
                (":to", to.ToString("yyyyMMddHHmmss")),
                (":toolId", toolId),
                (":service", service)
            };

            return await _repo.QueryAsync(sql, parameters, Map);
        }

        private CeisMsgLog Map(IDataReader r)
        {
            return new CeisMsgLog
            {
                ResId = r["RES_ID"].ToString() ?? "",
                TranTime = ParseOracleTimestamp(r["TRAN_TIME"]?.ToString()),
                SeqNum = Convert.ToInt32(r["SEQ_NUM"]),
                SystemNode = r["SYSTEM_NODE"].ToString() ?? "",
                ServerName = r["SERVER_NAME"].ToString() ?? "",
                SubNo = r["SUBNO"] == DBNull.Value ? null : Convert.ToInt32(r["SUBNO"]),
                ServiceName = r["SERVICE_NAME"].ToString() ?? "",
                Factory = r["FACTORY"].ToString() ?? "",
                LotId = r["LOT_ID"]?.ToString(),
                MsgId = r["MSG_ID"]?.ToString(),
                MsgType = r["MSG_TYPE"]?.ToString(),
                MsgText = r["MSG_TEXT"]?.ToString(),
                MsgCmf1 = r["MSG_CMF_1"]?.ToString(),
                MsgCmf2 = r["MSG_CMF_2"]?.ToString(),
                MsgCmf3 = r["MSG_CMF_3"]?.ToString(),
                MsgCmf4 = r["MSG_CMF_4"]?.ToString(),
                MsgCmf5 = r["MSG_CMF_5"]?.ToString(),
                MsgCmf6 = r["MSG_CMF_6"]?.ToString(),
                MsgCmf7 = r["MSG_CMF_7"]?.ToString(),
                MsgCmf8 = r["MSG_CMF_8"]?.ToString(),
                MsgCmf9 = r["MSG_CMF_9"]?.ToString(),
                MsgCmf10 = r["MSG_CMF_10"]?.ToString(),
                CreateUserId = r["CREATE_USER_ID"]?.ToString(),
                CreateTime = ParseOracleTimestampNullable(r["CREATE_TIME"]?.ToString()),
                UpdateUserId = r["UPDATE_USER_ID"]?.ToString(),
                UpdateTime = ParseOracleTimestampNullable(r["UPDATE_TIME"]?.ToString())
            };
        }

        private static DateTime ParseOracleTimestamp(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length < 14)
                return DateTime.MinValue;
            return DateTime.ParseExact(raw.Substring(0, 14), "yyyyMMddHHmmss", null);
        }

        private static DateTime? ParseOracleTimestampNullable(string? raw)
        {
            var dt = ParseOracleTimestamp(raw);
            return dt == DateTime.MinValue ? null : dt;
        }

        private List<CeisMsgLog> GetDummyLogs()
        {
            var now = DateTime.Now;
            return new List<CeisMsgLog>
            {
                new() { ResId = "STK201", TranTime = now.AddMinutes(-1), ServiceName = "MCS_U_transport_job_started_event", MsgText = "Transport job started.", Factory = "SG01", MsgId = "CMN-0000", SystemNode = "MPP1_MHSServer", ServerName = "MHSServer" },
                new() { ResId = "SBM301", TranTime = now.AddMinutes(-3), ServiceName = "EAPEIS_Process_State_Change", MsgText = "Process state changed to RUNNING.", Factory = "SG01", MsgId = "CMN-0000", SystemNode = "MPP1_EISServer", ServerName = "EISServer" },
                new() { ResId = "STR201", TranTime = now.AddMinutes(-5), ServiceName = "EAPEIS_Control_Mode_Change", MsgText = "Tool mode changed to REMOTE.", Factory = "SG01", MsgId = "CMN-0000", SystemNode = "MPP1_EISServer", ServerName = "EISServer" }
            };
        }
    }
}
