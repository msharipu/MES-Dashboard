using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
//using Windows.Media.Capture;

namespace MauiApp1
{

//    public class ToolService
//    {
//        private readonly IMesRepository _repo;
//        public ToolService(IMesRepository repo) => _repo = repo;

//        public Task<List<MesTool>> GetToolsAsync()
//        {
//            string sqlQuery = @"SELECT ras.RES_ID
//,ras.RES_DESC
//,ras.RES_TYPE
//,ras.RES_GRP_1
//,ras.RES_GRP_2
//,ras.RES_GRP_3
//,ras.RES_GRP_4
//,ras.RES_GRP_5
//,ras.RES_CMF_1
//,ras.RES_CMF_2
//,ras.RES_CMF_3
//,ras.RES_CMF_4
//,ras.RES_CMF_5
//,ras.RES_CMF_6
//,ras.RES_CMF_7
//,ras.RES_CMF_8
//,ras.RES_CMF_9
//,ras.RES_CMF_10
//,ras.RES_CMF_11
//,ras.RES_CMF_12
//,ras.RES_CMF_13
//,ras.RES_CMF_14
//,ras.RES_CMF_15
//,ras.RES_CMF_16
//,ras.RES_CMF_17
//,ras.RES_CMF_18
//,ras.RES_CMF_19
//,ras.RES_CMF_20
//,ras.AREA_ID
//,ras.SUB_AREA_ID
//,ras.PM_SCH_ENABLE_FLAG
//,ras.CREATE_USER_ID
//,ras.CREATE_TIME
//,ras.UPDATE_USER_ID
//,ras.UPDATE_TIME
//,ras.RES_UP_DOWN_FLAG
//,ras.RES_PRI_STS
//,ras.RES_STS_1
//,ras.RES_STS_2
//,ras.RES_STS_3
//,ras.RES_STS_4
//,ras.RES_STS_5
//,ras.RES_STS_6
//,ras.RES_STS_7
//,ras.RES_STS_8
//,ras.RES_STS_9
//,ras.RES_STS_10
//,ras.RES_CTRL_MODE
//,ras.RES_PROC_MODE
//,ras.LAST_RECIPE_ID
//,ras.PROC_COUNT
//,ras.LAST_START_TIME
//,ras.LAST_END_TIME
//,ras.LAST_DOWN_TIME
//,ras.LAST_EVENT_ID
//,ras.LAST_EVENT_TIME
//,ras.RES_SHORT_DESC
//,port.PORT_ID
//,port.PORT_SEQ
//,port.PORT_DESC
//,port.TRS_STATE
//,port.ASC_STATE
//,port.ASC_OBJ_ID
//,port.ACC_STATE
//,port.RSV_STATE
//,port.RSV_OBJ_ID
//,port.LOT_ID
//,port.CRR_ID
//,port.PORT_TYPE
//,port.LAST_HIST_SEQ
//,port.CREATE_USER_ID
//,port.CREATE_TIME
//,port.UPDATE_USER_ID
//,port.UPDATE_TIME
//FROM mrasresdef ras 
//LEFT JOIN  mraspotdef port ON port.RES_ID = ras.RES_ID 
//ORDER BY ras.RES_ID ";


//            return _repo.QueryAsync(
//                sqlQuery,
//                null,
//                ParseMapData);
//        }

//        private MesTool ParseMapData(System.Data.IDataReader reader)
//        {
//            return new MesTool
//            {
//                //RES_ID = reader["RES_ID"].ToString()!,
//                //RES_TYPE = reader["RES_TYPE"].ToString()!,
//                //AREA_ID = reader["AREA_ID"].ToString()!,
//                //RES_PRI_STS = reader["RES_PRI_STS"].ToString()!,
//                //LAST_START_TIME = reader["LAST_START_TIME"]?.ToString(),
//                //LAST_END_TIME = reader["LAST_END_TIME"]?.ToString(),
//                //LAST_DOWN_TIME = reader["LAST_DOWN_TIME"]?.ToString()

//                ResId = reader["RES_ID"].ToString(),
//                ResType = reader["RES_TYPE"].ToString()!,
//                AreaId = reader["AREA_ID"].ToString()!,
//                ResPriSts = reader["RES_PRI_STS"].ToString()!,
//                LastStartTime = reader["LAST_START_TIME"]?.ToString(),
//                LastEndTime = reader["LAST_END_TIME"]?.ToString(),
//                LAST_DOWN_TIME = reader["LAST_DOWN_TIME"]?.ToString()
//            };
//        }

//        public async Task<List<MesTool>> GetAllToolsAsync()
//        {
//            // Replace this with your real DB or CSV load
//            //await Task.Delay(100); // Simulate async DB call

//            string sqlQuery = @"SELECT ras.RES_ID
//,ras.RES_DESC
//,ras.RES_TYPE
//,ras.RES_GRP_1
//,ras.RES_GRP_2
//,ras.RES_GRP_3
//,ras.RES_GRP_4
//,ras.RES_GRP_5
//,ras.RES_CMF_1
//,ras.RES_CMF_2
//,ras.RES_CMF_3
//,ras.RES_CMF_4
//,ras.RES_CMF_5
//,ras.RES_CMF_6
//,ras.RES_CMF_7
//,ras.RES_CMF_8
//,ras.RES_CMF_9
//,ras.RES_CMF_10
//,ras.RES_CMF_11
//,ras.RES_CMF_12
//,ras.RES_CMF_13
//,ras.RES_CMF_14
//,ras.RES_CMF_15
//,ras.RES_CMF_16
//,ras.RES_CMF_17
//,ras.RES_CMF_18
//,ras.RES_CMF_19
//,ras.RES_CMF_20
//,ras.AREA_ID
//,ras.SUB_AREA_ID
//,ras.PM_SCH_ENABLE_FLAG
//,ras.CREATE_USER_ID
//,ras.CREATE_TIME
//,ras.UPDATE_USER_ID
//,ras.UPDATE_TIME
//,ras.RES_UP_DOWN_FLAG
//,ras.RES_PRI_STS
//,ras.RES_STS_1
//,ras.RES_STS_2
//,ras.RES_STS_3
//,ras.RES_STS_4
//,ras.RES_STS_5
//,ras.RES_STS_6
//,ras.RES_STS_7
//,ras.RES_STS_8
//,ras.RES_STS_9
//,ras.RES_STS_10
//,ras.RES_CTRL_MODE
//,ras.RES_PROC_MODE
//,ras.LAST_RECIPE_ID
//,ras.PROC_COUNT
//,ras.LAST_START_TIME
//,ras.LAST_END_TIME
//,ras.LAST_DOWN_TIME
//,ras.LAST_EVENT_ID
//,ras.LAST_EVENT_TIME
//,ras.RES_SHORT_DESC
//,port.PORT_ID
//,port.PORT_SEQ
//,port.PORT_DESC
//,port.TRS_STATE
//,port.ASC_STATE
//,port.ASC_OBJ_ID
//,port.ACC_STATE
//,port.RSV_STATE
//,port.RSV_OBJ_ID
//,port.LOT_ID
//,port.CRR_ID
//,port.PORT_TYPE
//,port.LAST_HIST_SEQ
//,port.CREATE_USER_ID
//,port.CREATE_TIME
//,port.UPDATE_USER_ID
//,port.UPDATE_TIME
//FROM mrasresdef ras 
//LEFT JOIN  mraspotdef port ON port.RES_ID = ras.RES_ID 
//ORDER BY ras.RES_ID ";

//            var result = new List<MesTool>();

//            using var conn = new OracleConnection(_connStr);
//            await conn.OpenAsync();

//            using var cmd = new OracleCommand(sqlQuery, conn);
//            using var reader = await cmd.ExecuteReaderAsync();

//            while (await reader.ReadAsync())
//            {
//                //LotId = reader["LOT_ID"].ToString()
//                var tool = result.FirstOrDefault(t => t.ResId == reader["RES_ID"].ToString());

//                if (tool == null)
//                {
//                    //assign all res.* returned columns to MesTool
//                    tool = new MesTool()
//                    {
//                        ResId = reader["RES_ID"].ToString(),
//                        ResDesc = reader["RES_DESC"].ToString(),
//                        ResType = reader["RES_TYPE"].ToString(),
//                        ResGrp1 = reader["RES_GRP_1"].ToString(),
//                        ResGrp2 = reader["RES_GRP_2"].ToString(),
//                        ResGrp3 = reader["RES_GRP_3"].ToString(),
//                        ResGrp4 = reader["RES_GRP_4"].ToString(),
//                        ResGrp5 = reader["RES_GRP_5"].ToString(),
//                        ResCmf1 = reader["RES_CMF_1"].ToString(),
//                        ResCmf2 = reader["RES_CMF_2"].ToString(),
//                        ResCmf3 = reader["RES_CMF_3"].ToString(),
//                        ResCmf4 = reader["RES_CMF_4"].ToString(),
//                        ResCmf5 = reader["RES_CMF_5"].ToString(),
//                        ResCmf6 = reader["RES_CMF_6"].ToString(),
//                        ResCmf7 = reader["RES_CMF_7"].ToString(),
//                        ResCmf8 = reader["RES_CMF_8"].ToString(),
//                        ResCmf9 = reader["RES_CMF_9"].ToString(),
//                        ResCmf10 = reader["RES_CMF_10"].ToString(),
//                        ResCmf11 = reader["RES_CMF_11"].ToString(),
//                        ResCmf12 = reader["RES_CMF_12"].ToString(),
//                        ResCmf13 = reader["RES_CMF_13"].ToString(),
//                        ResCmf14 = reader["RES_CMF_14"].ToString(),
//                        ResCmf15 = reader["RES_CMF_15"].ToString(),
//                        ResCmf16 = reader["RES_CMF_16"].ToString(),
//                        ResCmf17 = reader["RES_CMF_17"].ToString(),
//                        ResCmf18 = reader["RES_CMF_18"].ToString(),
//                        ResCmf19 = reader["RES_CMF_19"].ToString(),
//                        ResCmf20 = reader["RES_CMF_20"].ToString(),
//                        AreaId = reader["AREA_ID"].ToString(),
//                        SubAreaId = reader["SUB_AREA_ID"].ToString(),
//                        PmSchEnableFlag = reader["PM_SCH_ENABLE_FLAG"]?.ToString(),
//                        CreateUserId = reader["CREATE_USER_ID"].ToString(),
//                        CreateTime = reader["CREATE_TIME"].ToString(),
//                        UpdateUserId = reader["UPDATE_USER_ID"].ToString(),
//                        UpdateTime = reader["UPDATE_TIME"].ToString(),
//                        ResUpDownFlag = reader["RES_UP_DOWN_FLAG"].ToString(),
//                        ResPriSts = reader["RES_PRI_STS"].ToString(),
//                        ResSts1 = reader["RES_STS_1"].ToString(),
//                        ResSts2 = reader["RES_STS_2"].ToString(),
//                        ResSts3 = reader["RES_STS_3"].ToString(),
//                        ResSts4 = reader["RES_STS_4"].ToString(),
//                        ResSts5 = reader["RES_STS_5"].ToString(),
//                        ResSts6 = reader["RES_STS_6"].ToString(),
//                        ResSts7 = reader["RES_STS_7"].ToString(),
//                        ResSts8 = reader["RES_STS_8"].ToString(),
//                        ResSts9 = reader["RES_STS_9"].ToString(),
//                        ResSts10 = reader["RES_STS_10"].ToString(),
//                        ResCtrlMode = reader["RES_CTRL_MODE"].ToString(),
//                        ResProcMode = reader["RES_PROC_MODE"].ToString(),
//                        LastRecipeId = reader["LAST_RECIPE_ID"].ToString(),
//                        ProcCount = reader["PROC_COUNT"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PROC_COUNT"]),
//                        LastStartTime = reader["LAST_START_TIME"].ToString(),
//                        LastEndTime = reader["LAST_END_TIME"].ToString(),
//                        LastDownTime = reader["LAST_DOWN_TIME"].ToString(),
//                        LastEventId = reader["LAST_EVENT_ID"].ToString(),
//                        LastEventTime = reader["LAST_EVENT_TIME"].ToString(),
//                        ResShortDesc = reader["RES_SHORT_DESC"].ToString(),
//                    };

//                    if (!string.IsNullOrEmpty(reader["PORT_ID"].ToString()))
//                    {
//                        tool.Ports.Add(new PortDetail
//                        {
//                            PortId = reader["PORT_ID"].ToString(),
//                            PortSeq = Convert.ToInt32(reader["PORT_SEQ"]),
//                            PortDesc = reader["PORT_DESC"].ToString(),
//                            TrsState = reader["TRS_STATE"].ToString(),
//                            AscState = reader["ASC_STATE"].ToString(),
//                            AscObjId = reader["ASC_OBJ_ID"].ToString(),
//                            AccState = reader["ACC_STATE"].ToString(),
//                            RsvState = reader["RSV_STATE"].ToString(),
//                            RsvObjId = reader["RSV_OBJ_ID"].ToString(),
//                            LotId = reader["LOT_ID"].ToString(),
//                            CrrId = reader["CRR_ID"].ToString(),
//                            PortType = reader["PORT_TYPE"].ToString(),
//                            LastHistSeq = Convert.ToInt64(reader["LAST_HIST_SEQ"]),
//                            CreateUserId = reader["CREATE_USER_ID"].ToString(),
//                            CreateTime = reader["CREATE_TIME"].ToString(),
//                            UpdateUserId = reader["UPDATE_USER_ID"].ToString(),
//                            UpdateTime = reader["UPDATE_TIME"].ToString()
//                        });
//                    }


//                    result.Add(tool);
//                }
//                else if (!string.IsNullOrEmpty(reader["PORT_ID"].ToString()))
//                {
//                    tool.Ports.Add(new PortDetail
//                    {
//                        PortId = reader["PORT_ID"].ToString(),
//                        PortSeq = Convert.ToInt32(reader["PORT_SEQ"]),
//                        PortDesc = reader["PORT_DESC"].ToString(),
//                        TrsState = reader["TRS_STATE"].ToString(),
//                        AscState = reader["ASC_STATE"].ToString(),
//                        AscObjId = reader["ASC_OBJ_ID"].ToString(),
//                        AccState = reader["ACC_STATE"].ToString(),
//                        RsvState = reader["RSV_STATE"].ToString(),
//                        RsvObjId = reader["RSV_OBJ_ID"].ToString(),
//                        LotId = reader["LOT_ID"].ToString(),
//                        CrrId = reader["CRR_ID"].ToString(),
//                        PortType = reader["PORT_TYPE"].ToString(),
//                        LastHistSeq = Convert.ToInt64(reader["LAST_HIST_SEQ"]),
//                        CreateUserId = reader["CREATE_USER_ID"].ToString(),
//                        CreateTime = reader["CREATE_TIME"].ToString(),
//                        UpdateUserId = reader["UPDATE_USER_ID"].ToString(),
//                        UpdateTime = reader["UPDATE_TIME"].ToString()
//                    });

//                    tool.Ports = tool.Ports.OrderBy(p => p.PortSeq).ToList(); // Ensure ports are ordered by PortSeq
//                }

//            }

//            return result;
//        }


//    }

}
