using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp1
{
    public class CeisLogService
    {
        private readonly IMesRepository? _repo;
        private readonly bool _useDummyData = true; // Toggle this off when ready for Oracle

        public CeisLogService(IMesRepository? repo = null)
        {
            _repo = repo;
        }

        public async Task<List<CeisLogRow>> GetLogsAsync(DateTime from, DateTime to, string? toolId = null, string? lotId = null)
        {
            if (_useDummyData)
            {
                return await Task.FromResult(GetDummyLogs());
            }

            string sql = @"
                SELECT TIMESTAMP, TOOL_ID, PORT_ID, LOT_ID, EVENT_TYPE, MESSAGE, STATUS, HOST_CMD, DURATION_SEC, OPERATOR_ID
                FROM CEIS_LOG
                WHERE TIMESTAMP BETWEEN :from AND :to
                  AND (:toolId IS NULL OR TOOL_ID = :toolId)
                  AND (:lotId IS NULL OR LOT_ID = :lotId)
                ORDER BY TIMESTAMP DESC";

            var parameters = new (string, object?)[] {
                (":from", from),
                (":to", to),
                (":toolId", toolId),
                (":lotId", lotId)
            };

            return await _repo!.QueryAsync(sql, parameters, r => Map(r));
        }

        private CeisLogRow Map(IDataReader r)
        {
            return new CeisLogRow
            {
                Timestamp = r.GetDateTime(0),
                ToolId = r.IsDBNull(1) ? "" : r.GetString(1),
                PortId = r.IsDBNull(2) ? null : r.GetString(2),
                LotId = r.IsDBNull(3) ? null : r.GetString(3),
                EventType = r.IsDBNull(4) ? null : r.GetString(4),
                Message = r.IsDBNull(5) ? null : r.GetString(5),
                Status = r.IsDBNull(6) ? null : r.GetString(6),
                HostCommand = r.IsDBNull(7) ? null : r.GetString(7),
                DurationSec = r.IsDBNull(8) ? null : Convert.ToDouble(r.GetValue(8)),
                OperatorId = r.IsDBNull(9) ? null : r.GetString(9)
            };
        }

        // -----------------------------------------------
        // Dummy test data for UI development
        // -----------------------------------------------
        private List<CeisLogRow> GetDummyLogs()
        {
            var now = DateTime.Now;
            return new List<CeisLogRow>
            {
                new()
                {
                    Timestamp = now.AddMinutes(-5),
                    ToolId = "ETCH201",
                    PortId = "P01",
                    LotId = "A20251009001",
                    EventType = "UnloadReady",
                    Message = "Unload ready check failed — missing wafer 14",
                    Status = "Error",
                    HostCommand = "CMD_UNLOAD_READY",
                    DurationSec = 2.45,
                    OperatorId = "AUTOHOST"
                },
                new()
                {
                    Timestamp = now.AddMinutes(-12),
                    ToolId = "CVD102",
                    PortId = "P02",
                    LotId = "A20251009002",
                    EventType = "StartLot",
                    Message = "Lot started successfully",
                    Status = "Info",
                    HostCommand = "CMD_START_LOT",
                    DurationSec = 1.12,
                    OperatorId = "OP_JAMES"
                },
                new()
                {
                    Timestamp = now.AddMinutes(-20),
                    ToolId = "CMP301",
                    PortId = "P03",
                    LotId = "A20251009003",
                    EventType = "Alarm",
                    Message = "Pressure too low — system retrying",
                    Status = "Warning",
                    HostCommand = "CMD_ALARM",
                    DurationSec = 0.88,
                    OperatorId = "AUTOHOST"
                },
                new()
                {
                    Timestamp = now.AddMinutes(-28),
                    ToolId = "LITHO401",
                    PortId = "P02",
                    LotId = "A20251009004",
                    EventType = "EndLot",
                    Message = "Lot completed successfully",
                    Status = "Info",
                    HostCommand = "CMD_END_LOT",
                    DurationSec = 3.75,
                    OperatorId = "OP_SARAH"
                }
            };
        }
    }

    public class CeisLogRow
    {
        public DateTime Timestamp { get; set; }
        public string ToolId { get; set; } = string.Empty;
        public string? PortId { get; set; }
        public string? LotId { get; set; }
        public string? EventType { get; set; }
        public string? Message { get; set; }
        public string? Status { get; set; }
        public string? HostCommand { get; set; }
        public double? DurationSec { get; set; }
        public string? OperatorId { get; set; }
    }

}
