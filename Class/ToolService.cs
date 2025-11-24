
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//using Windows.Media.Capture;

namespace MauiApp1
{

    public class ToolService
    {
        private readonly IMesRepository _repo;
        public ToolService(IMesRepository repo) => _repo = repo;

        public async Task<List<MesTool>> GetAllToolsAsync()
        {
            const string sql = SQLQuery.GetResourceAndPortByResourceID;

            // 1) Pull flat rows
            var flat = await _repo.QueryAsync(sql, null, MapFlat);

            // 2) Aggregate by RES_ID efficiently
            var dict = new Dictionary<string, MesTool>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in flat)
            {
                if (!dict.TryGetValue(row.RES_ID, out var tool))
                {
                    tool = new MesTool
                    {
                        ResId = row.RES_ID,
                        ResDesc = row.RES_DESC,
                        ResType = row.RES_TYPE,
                        ResGrp1 = row.RES_GRP_1,
                        ResGrp2 = row.RES_GRP_2,
                        ResGrp3 = row.RES_GRP_3,
                        ResGrp4 = row.RES_GRP_4,
                        ResGrp5 = row.RES_GRP_5,
                        ResCmf1 = row.RES_CMF_1,
                        ResCmf2 = row.RES_CMF_2,
                        ResCmf3 = row.RES_CMF_3,
                        ResCmf4 = row.RES_CMF_4,
                        ResCmf5 = row.RES_CMF_5,
                        ResCmf6 = row.RES_CMF_6,
                        ResCmf7 = row.RES_CMF_7,
                        ResCmf8 = row.RES_CMF_8,
                        ResCmf9 = row.RES_CMF_9,
                        ResCmf10 = row.RES_CMF_10,
                        ResCmf11 = row.RES_CMF_11,
                        ResCmf12 = row.RES_CMF_12,
                        ResCmf13 = row.RES_CMF_13,
                        ResCmf14 = row.RES_CMF_14,
                        ResCmf15 = row.RES_CMF_15,
                        ResCmf16 = row.RES_CMF_16,
                        ResCmf17 = row.RES_CMF_17,
                        ResCmf18 = row.RES_CMF_18,
                        ResCmf19 = row.RES_CMF_19,
                        ResCmf20 = row.RES_CMF_20,
                        AreaId = row.AREA_ID,
                        SubAreaId = row.SUB_AREA_ID,
                        PmSchEnableFlag = row.PM_SCH_ENABLE_FLAG,
                        CreateUserId = row.RAS_CREATE_USER_ID,
                        CreateTime = row.RAS_CREATE_TIME,
                        UpdateUserId = row.RAS_UPDATE_USER_ID,
                        UpdateTime = row.RAS_UPDATE_TIME,
                        ResUpDownFlag = row.RES_UP_DOWN_FLAG,
                        ResPriSts = row.RES_PRI_STS,
                        ResSts1 = row.RES_STS_1,
                        ResSts2 = row.RES_STS_2,
                        ResSts3 = row.RES_STS_3,
                        ResSts4 = row.RES_STS_4,
                        ResSts5 = row.RES_STS_5,
                        ResSts6 = row.RES_STS_6,
                        ResSts7 = row.RES_STS_7,
                        ResSts8 = row.RES_STS_8,
                        ResSts9 = row.RES_STS_9,
                        ResSts10 = row.RES_STS_10,
                        ResCtrlMode = row.RES_CTRL_MODE,
                        ResProcMode = row.RES_PROC_MODE,
                        LastRecipeId = row.LAST_RECIPE_ID,
                        ProcCount = row.PROC_COUNT ?? 0,
                        LastStartTime = row.LAST_START_TIME,
                        LastEndTime = row.LAST_END_TIME,
                        LastDownTime = row.LAST_DOWN_TIME,
                        LastEventId = row.LAST_EVENT_ID,
                        LastEventTime = row.LAST_EVENT_TIME,
                        ResShortDesc = row.RES_SHORT_DESC,
                        Ports = new List<PortDetail>()
                    };
                    dict[row.RES_ID] = tool;
                }

                // add a port when present
                if (!string.IsNullOrWhiteSpace(row.PORT_ID))
                {
                    tool.Ports.Add(new PortDetail
                    {
                        PortId = row.PORT_ID!,
                        PortSeq = row.PORT_SEQ,
                        PortDesc = row.PORT_DESC,
                        TrsState = row.TRS_STATE,
                        AscState = row.ASC_STATE,
                        AscObjId = row.ASC_OBJ_ID,
                        AccState = row.ACC_STATE,
                        RsvState = row.RSV_STATE,
                        RsvObjId = row.RSV_OBJ_ID,
                        LotId = row.LOT_ID,
                        CrrId = row.CRR_ID,
                        PortType = row.PORT_TYPE,
                        LastHistSeq = row.LAST_HIST_SEQ,
                        CreateUserId = row.PORT_CREATE_USER_ID,
                        CreateTime = row.PORT_CREATE_TIME,
                        UpdateUserId = row.PORT_UPDATE_USER_ID,
                        UpdateTime = row.PORT_UPDATE_TIME
                    });
                }
            }

            // sort ports once per tool (already ordered in SQL; this is defensive)
            foreach (var t in dict.Values)
                t.Ports = t.Ports.OrderBy(p => p.PortSeq).ToList();

            return dict.Values
                       .OrderBy(t => t.ResId, StringComparer.OrdinalIgnoreCase)
                       .ToList();
        }

        private static FlatRow MapFlat(IDataReader r) => new()
        {
            RES_ID = S(r, "RES_ID"),
            RES_DESC = S(r, "RES_DESC"),
            RES_TYPE = S(r, "RES_TYPE"),
            RES_GRP_1 = S(r, "RES_GRP_1"),
            RES_GRP_2 = S(r, "RES_GRP_2"),
            RES_GRP_3 = S(r, "RES_GRP_3"),
            RES_GRP_4 = S(r, "RES_GRP_4"),
            RES_GRP_5 = S(r, "RES_GRP_5"),
            RES_CMF_1 = S(r, "RES_CMF_1"),
            RES_CMF_2 = S(r, "RES_CMF_2"),
            RES_CMF_3 = S(r, "RES_CMF_3"),
            RES_CMF_4 = S(r, "RES_CMF_4"),
            RES_CMF_5 = S(r, "RES_CMF_5"),
            RES_CMF_6 = S(r, "RES_CMF_6"),
            RES_CMF_7 = S(r, "RES_CMF_7"),
            RES_CMF_8 = S(r, "RES_CMF_8"),
            RES_CMF_9 = S(r, "RES_CMF_9"),
            RES_CMF_10 = S(r, "RES_CMF_10"),
            RES_CMF_11 = S(r, "RES_CMF_11"),
            RES_CMF_12 = S(r, "RES_CMF_12"),
            RES_CMF_13 = S(r, "RES_CMF_13"),
            RES_CMF_14 = S(r, "RES_CMF_14"),
            RES_CMF_15 = S(r, "RES_CMF_15"),
            RES_CMF_16 = S(r, "RES_CMF_16"),
            RES_CMF_17 = S(r, "RES_CMF_17"),
            RES_CMF_18 = S(r, "RES_CMF_18"),
            RES_CMF_19 = S(r, "RES_CMF_19"),
            RES_CMF_20 = S(r, "RES_CMF_20"),
            AREA_ID = S(r, "AREA_ID"),
            SUB_AREA_ID = S(r, "SUB_AREA_ID"),
            PM_SCH_ENABLE_FLAG = S(r, "PM_SCH_ENABLE_FLAG"),
            RAS_CREATE_USER_ID = S(r, "RAS_CREATE_USER_ID"),
            RAS_CREATE_TIME = S(r, "RAS_CREATE_TIME"),
            RAS_UPDATE_USER_ID = S(r, "RAS_UPDATE_USER_ID"),
            RAS_UPDATE_TIME = S(r, "RAS_UPDATE_TIME"),
            RES_UP_DOWN_FLAG = S(r, "RES_UP_DOWN_FLAG"),
            RES_PRI_STS = S(r, "RES_PRI_STS"),
            RES_STS_1 = S(r, "RES_STS_1"),
            RES_STS_2 = S(r, "RES_STS_2"),
            RES_STS_3 = S(r, "RES_STS_3"),
            RES_STS_4 = S(r, "RES_STS_4"),
            RES_STS_5 = S(r, "RES_STS_5"),
            RES_STS_6 = S(r, "RES_STS_6"),
            RES_STS_7 = S(r, "RES_STS_7"),
            RES_STS_8 = S(r, "RES_STS_8"),
            RES_STS_9 = S(r, "RES_STS_9"),
            RES_STS_10 = S(r, "RES_STS_10"),
            RES_CTRL_MODE = S(r, "RES_CTRL_MODE"),
            RES_PROC_MODE = S(r, "RES_PROC_MODE"),
            LAST_RECIPE_ID = S(r, "LAST_RECIPE_ID"),
            PROC_COUNT = I32N(r, "PROC_COUNT"),
            LAST_START_TIME = S(r, "LAST_START_TIME"),
            LAST_END_TIME = S(r, "LAST_END_TIME"),
            LAST_DOWN_TIME = S(r, "LAST_DOWN_TIME"),
            LAST_EVENT_ID = S(r, "LAST_EVENT_ID"),
            LAST_EVENT_TIME = S(r, "LAST_EVENT_TIME"),
            RES_SHORT_DESC = S(r, "RES_SHORT_DESC"),

            PORT_ID = S(r, "PORT_ID"),
            PORT_SEQ = I32N(r, "PORT_SEQ"),
            PORT_DESC = S(r, "PORT_DESC"),
            TRS_STATE = S(r, "TRS_STATE"),
            ASC_STATE = S(r, "ASC_STATE"),
            ASC_OBJ_ID = S(r, "ASC_OBJ_ID"),
            ACC_STATE = S(r, "ACC_STATE"),
            RSV_STATE = S(r, "RSV_STATE"),
            RSV_OBJ_ID = S(r, "RSV_OBJ_ID"),
            LOT_ID = S(r, "LOT_ID"),
            CRR_ID = S(r, "CRR_ID"),
            PORT_TYPE = S(r, "PORT_TYPE"),
            LAST_HIST_SEQ = I64N(r, "LAST_HIST_SEQ"),
            PORT_CREATE_USER_ID = S(r, "PORT_CREATE_USER_ID"),
            PORT_CREATE_TIME = S(r, "PORT_CREATE_TIME"),
            PORT_UPDATE_USER_ID = S(r, "PORT_UPDATE_USER_ID"),
            PORT_UPDATE_TIME = S(r, "PORT_UPDATE_TIME"),
        };

        private static string S(IDataRecord r, string name)
       => r[name] == DBNull.Value ? "" : Convert.ToString(r[name])!;

        private static int? I32N(IDataRecord r, string name)
            => r[name] == DBNull.Value ? (int?)null : Convert.ToInt32(r[name]);

        private static long? I64N(IDataRecord r, string name)
            => r[name] == DBNull.Value ? (long?)null : Convert.ToInt64(r[name]);

        private sealed class FlatRow
        {
            // ras.*
            public string RES_ID { get; set; } = "";
            public string RES_DESC { get; set; } = "";
            public string RES_TYPE { get; set; } = "";
            public string RES_GRP_1 { get; set; } = "";
            public string RES_GRP_2 { get; set; } = "";
            public string RES_GRP_3 { get; set; } = "";
            public string RES_GRP_4 { get; set; } = "";
            public string RES_GRP_5 { get; set; } = "";
            public string RES_CMF_1 { get; set; } = "";
            public string RES_CMF_2 { get; set; } = "";
            public string RES_CMF_3 { get; set; } = "";
            public string RES_CMF_4 { get; set; } = "";
            public string RES_CMF_5 { get; set; } = "";
            public string RES_CMF_6 { get; set; } = "";
            public string RES_CMF_7 { get; set; } = "";
            public string RES_CMF_8 { get; set; } = "";
            public string RES_CMF_9 { get; set; } = "";
            public string RES_CMF_10 { get; set; } = "";
            public string RES_CMF_11 { get; set; } = "";
            public string RES_CMF_12 { get; set; } = "";
            public string RES_CMF_13 { get; set; } = "";
            public string RES_CMF_14 { get; set; } = "";
            public string RES_CMF_15 { get; set; } = "";
            public string RES_CMF_16 { get; set; } = "";
            public string RES_CMF_17 { get; set; } = "";
            public string RES_CMF_18 { get; set; } = "";
            public string RES_CMF_19 { get; set; } = "";
            public string RES_CMF_20 { get; set; } = "";
            public string AREA_ID { get; set; } = "";
            public string SUB_AREA_ID { get; set; } = "";
            public string PM_SCH_ENABLE_FLAG { get; set; } = "";
            public string RAS_CREATE_USER_ID { get; set; } = "";
            public string RAS_CREATE_TIME { get; set; } = "";
            public string RAS_UPDATE_USER_ID { get; set; } = "";
            public string RAS_UPDATE_TIME { get; set; } = "";
            public string RES_UP_DOWN_FLAG { get; set; } = "";
            public string RES_PRI_STS { get; set; } = "";
            public string RES_STS_1 { get; set; } = "";
            public string RES_STS_2 { get; set; } = "";
            public string RES_STS_3 { get; set; } = "";
            public string RES_STS_4 { get; set; } = "";
            public string RES_STS_5 { get; set; } = "";
            public string RES_STS_6 { get; set; } = "";
            public string RES_STS_7 { get; set; } = "";
            public string RES_STS_8 { get; set; } = "";
            public string RES_STS_9 { get; set; } = "";
            public string RES_STS_10 { get; set; } = "";
            public string RES_CTRL_MODE { get; set; } = "";
            public string RES_PROC_MODE { get; set; } = "";
            public string LAST_RECIPE_ID { get; set; } = "";
            public int? PROC_COUNT { get; set; }
            public string LAST_START_TIME { get; set; } = "";
            public string LAST_END_TIME { get; set; } = "";
            public string LAST_DOWN_TIME { get; set; } = "";
            public string LAST_EVENT_ID { get; set; } = "";
            public string LAST_EVENT_TIME { get; set; } = "";
            public string RES_SHORT_DESC { get; set; } = "";

            // port.*
            public string? PORT_ID { get; set; }
            public int? PORT_SEQ { get; set; }
            public string? PORT_DESC { get; set; }
            public string? TRS_STATE { get; set; }
            public string? ASC_STATE { get; set; }
            public string? ASC_OBJ_ID { get; set; }
            public string? ACC_STATE { get; set; }
            public string? RSV_STATE { get; set; }
            public string? RSV_OBJ_ID { get; set; }
            public string? LOT_ID { get; set; }
            public string? CRR_ID { get; set; }
            public string? PORT_TYPE { get; set; }
            public long? LAST_HIST_SEQ { get; set; }
            public string? PORT_CREATE_USER_ID { get; set; }
            public string? PORT_CREATE_TIME { get; set; }
            public string? PORT_UPDATE_USER_ID { get; set; }
            public string? PORT_UPDATE_TIME { get; set; }
        }
    }

}
