using System.Data;
using MES.Dashboard.Application.Interfaces.Repositories;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Operations.Contracts;

namespace MES.Dashboard.Infrastructure.Oracle;

public sealed class ToolQueryService(IMesRepository repo) : IToolQueryService
{
    public const string ContextName = OracleServiceContexts.ToolUtilization;

    private const string GetResourceAndPortByResourceIdSql = @"
SELECT
  ras.RES_ID, ras.RES_DESC, ras.RES_TYPE,
  ras.RES_GRP_1, ras.RES_GRP_2, ras.RES_GRP_3, ras.RES_GRP_4, ras.RES_GRP_5,
  ras.RES_CMF_1, ras.RES_CMF_2, ras.RES_CMF_3, ras.RES_CMF_4, ras.RES_CMF_5,
  ras.RES_CMF_6, ras.RES_CMF_7, ras.RES_CMF_8, ras.RES_CMF_9, ras.RES_CMF_10,
  ras.RES_CMF_11, ras.RES_CMF_12, ras.RES_CMF_13, ras.RES_CMF_14, ras.RES_CMF_15,
  ras.RES_CMF_16, ras.RES_CMF_17, ras.RES_CMF_18, ras.RES_CMF_19, ras.RES_CMF_20,
  ras.AREA_ID, ras.SUB_AREA_ID, ras.PM_SCH_ENABLE_FLAG,
  ras.CREATE_USER_ID   AS RAS_CREATE_USER_ID,
  ras.CREATE_TIME      AS RAS_CREATE_TIME,
  ras.UPDATE_USER_ID   AS RAS_UPDATE_USER_ID,
  ras.UPDATE_TIME      AS RAS_UPDATE_TIME,
  ras.RES_UP_DOWN_FLAG, ras.RES_PRI_STS,
  ras.RES_STS_1, ras.RES_STS_2, ras.RES_STS_3, ras.RES_STS_4, ras.RES_STS_5,
  ras.RES_STS_6, ras.RES_STS_7, ras.RES_STS_8, ras.RES_STS_9, ras.RES_STS_10,
  ras.RES_CTRL_MODE, ras.RES_PROC_MODE, ras.LAST_RECIPE_ID, ras.PROC_COUNT,
  ras.LAST_START_TIME, ras.LAST_END_TIME, ras.LAST_DOWN_TIME,
  ras.LAST_EVENT_ID, ras.LAST_EVENT_TIME, ras.RES_SHORT_DESC,
  port.PORT_ID,
  port.PORT_SEQ,
  port.PORT_DESC,
  port.TRS_STATE,
  port.ASC_STATE,
  port.ASC_OBJ_ID,
  port.ACC_STATE,
  port.RSV_STATE,
  port.RSV_OBJ_ID,
  port.LOT_ID,
  port.CRR_ID,
  port.PORT_TYPE,
  port.LAST_HIST_SEQ,
  port.CREATE_USER_ID  AS PORT_CREATE_USER_ID,
  port.CREATE_TIME     AS PORT_CREATE_TIME,
  port.UPDATE_USER_ID  AS PORT_UPDATE_USER_ID,
  port.UPDATE_TIME     AS PORT_UPDATE_TIME
FROM MRASRESDEF ras
LEFT JOIN MRASPOTDEF port
  ON port.RES_ID = ras.RES_ID
ORDER BY ras.RES_ID, port.PORT_SEQ";

    public async Task<List<MesTool>> GetAllToolsAsync()
    {
        var flat = await repo.QueryAsync(GetResourceAndPortByResourceIdSql, null, MapFlat);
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

            if (!string.IsNullOrWhiteSpace(row.PORT_ID))
            {
                tool.Ports.Add(new PortDetail
                {
                    PortId = row.PORT_ID!,
                    PortSeq = row.PORT_SEQ,
                    PortDesc = row.PORT_DESC ?? string.Empty,
                    TrsState = row.TRS_STATE ?? string.Empty,
                    AscState = row.ASC_STATE ?? string.Empty,
                    AscObjId = row.ASC_OBJ_ID ?? string.Empty,
                    AccState = row.ACC_STATE ?? string.Empty,
                    RsvState = row.RSV_STATE ?? string.Empty,
                    RsvObjId = row.RSV_OBJ_ID ?? string.Empty,
                    LotId = row.LOT_ID ?? string.Empty,
                    CrrId = row.CRR_ID ?? string.Empty,
                    PortType = row.PORT_TYPE ?? string.Empty,
                    LastHistSeq = row.LAST_HIST_SEQ,
                    CreateUserId = row.PORT_CREATE_USER_ID ?? string.Empty,
                    CreateTime = row.PORT_CREATE_TIME ?? string.Empty,
                    UpdateUserId = row.PORT_UPDATE_USER_ID ?? string.Empty,
                    UpdateTime = row.PORT_UPDATE_TIME ?? string.Empty
                });
            }
        }

        foreach (var tool in dict.Values)
        {
            tool.Ports = tool.Ports.OrderBy(p => p.PortSeq).ToList();
        }

        return dict.Values.OrderBy(t => t.ResId, StringComparer.OrdinalIgnoreCase).ToList();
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
        => r[name] == DBNull.Value ? string.Empty : Convert.ToString(r[name])!;

    private static int? I32N(IDataRecord r, string name)
        => r[name] == DBNull.Value ? (int?)null : Convert.ToInt32(r[name]);

    private static long? I64N(IDataRecord r, string name)
        => r[name] == DBNull.Value ? (long?)null : Convert.ToInt64(r[name]);

    private sealed class FlatRow
    {
        public string RES_ID { get; set; } = string.Empty;
        public string RES_DESC { get; set; } = string.Empty;
        public string RES_TYPE { get; set; } = string.Empty;
        public string RES_GRP_1 { get; set; } = string.Empty;
        public string RES_GRP_2 { get; set; } = string.Empty;
        public string RES_GRP_3 { get; set; } = string.Empty;
        public string RES_GRP_4 { get; set; } = string.Empty;
        public string RES_GRP_5 { get; set; } = string.Empty;
        public string RES_CMF_1 { get; set; } = string.Empty;
        public string RES_CMF_2 { get; set; } = string.Empty;
        public string RES_CMF_3 { get; set; } = string.Empty;
        public string RES_CMF_4 { get; set; } = string.Empty;
        public string RES_CMF_5 { get; set; } = string.Empty;
        public string RES_CMF_6 { get; set; } = string.Empty;
        public string RES_CMF_7 { get; set; } = string.Empty;
        public string RES_CMF_8 { get; set; } = string.Empty;
        public string RES_CMF_9 { get; set; } = string.Empty;
        public string RES_CMF_10 { get; set; } = string.Empty;
        public string RES_CMF_11 { get; set; } = string.Empty;
        public string RES_CMF_12 { get; set; } = string.Empty;
        public string RES_CMF_13 { get; set; } = string.Empty;
        public string RES_CMF_14 { get; set; } = string.Empty;
        public string RES_CMF_15 { get; set; } = string.Empty;
        public string RES_CMF_16 { get; set; } = string.Empty;
        public string RES_CMF_17 { get; set; } = string.Empty;
        public string RES_CMF_18 { get; set; } = string.Empty;
        public string RES_CMF_19 { get; set; } = string.Empty;
        public string RES_CMF_20 { get; set; } = string.Empty;
        public string AREA_ID { get; set; } = string.Empty;
        public string SUB_AREA_ID { get; set; } = string.Empty;
        public string PM_SCH_ENABLE_FLAG { get; set; } = string.Empty;
        public string RAS_CREATE_USER_ID { get; set; } = string.Empty;
        public string RAS_CREATE_TIME { get; set; } = string.Empty;
        public string RAS_UPDATE_USER_ID { get; set; } = string.Empty;
        public string RAS_UPDATE_TIME { get; set; } = string.Empty;
        public string RES_UP_DOWN_FLAG { get; set; } = string.Empty;
        public string RES_PRI_STS { get; set; } = string.Empty;
        public string RES_STS_1 { get; set; } = string.Empty;
        public string RES_STS_2 { get; set; } = string.Empty;
        public string RES_STS_3 { get; set; } = string.Empty;
        public string RES_STS_4 { get; set; } = string.Empty;
        public string RES_STS_5 { get; set; } = string.Empty;
        public string RES_STS_6 { get; set; } = string.Empty;
        public string RES_STS_7 { get; set; } = string.Empty;
        public string RES_STS_8 { get; set; } = string.Empty;
        public string RES_STS_9 { get; set; } = string.Empty;
        public string RES_STS_10 { get; set; } = string.Empty;
        public string RES_CTRL_MODE { get; set; } = string.Empty;
        public string RES_PROC_MODE { get; set; } = string.Empty;
        public string LAST_RECIPE_ID { get; set; } = string.Empty;
        public int? PROC_COUNT { get; set; }
        public string LAST_START_TIME { get; set; } = string.Empty;
        public string LAST_END_TIME { get; set; } = string.Empty;
        public string LAST_DOWN_TIME { get; set; } = string.Empty;
        public string LAST_EVENT_ID { get; set; } = string.Empty;
        public string LAST_EVENT_TIME { get; set; } = string.Empty;
        public string RES_SHORT_DESC { get; set; } = string.Empty;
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
