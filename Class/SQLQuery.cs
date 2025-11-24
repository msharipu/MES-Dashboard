using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp1
{
    public class SQLQuery
    {
        public const string GetResourceById = "SELECT * FROM resources WHERE id = :id";
        public const string GetResourceAndPortByResourceID = "SELECT\r\n  ras.RES_ID, ras.RES_DESC, ras.RES_TYPE,\r\n  ras.RES_GRP_1, ras.RES_GRP_2, ras.RES_GRP_3, ras.RES_GRP_4, ras.RES_GRP_5,\r\n  ras.RES_CMF_1, ras.RES_CMF_2, ras.RES_CMF_3, ras.RES_CMF_4, ras.RES_CMF_5,\r\n  ras.RES_CMF_6, ras.RES_CMF_7, ras.RES_CMF_8, ras.RES_CMF_9, ras.RES_CMF_10,\r\n  ras.RES_CMF_11, ras.RES_CMF_12, ras.RES_CMF_13, ras.RES_CMF_14, ras.RES_CMF_15,\r\n  ras.RES_CMF_16, ras.RES_CMF_17, ras.RES_CMF_18, ras.RES_CMF_19, ras.RES_CMF_20,\r\n  ras.AREA_ID, ras.SUB_AREA_ID, ras.PM_SCH_ENABLE_FLAG,\r\n  ras.CREATE_USER_ID   AS RAS_CREATE_USER_ID,\r\n  ras.CREATE_TIME      AS RAS_CREATE_TIME,\r\n  ras.UPDATE_USER_ID   AS RAS_UPDATE_USER_ID,\r\n  ras.UPDATE_TIME      AS RAS_UPDATE_TIME,\r\n  ras.RES_UP_DOWN_FLAG, ras.RES_PRI_STS,\r\n  ras.RES_STS_1, ras.RES_STS_2, ras.RES_STS_3, ras.RES_STS_4, ras.RES_STS_5,\r\n  ras.RES_STS_6, ras.RES_STS_7, ras.RES_STS_8, ras.RES_STS_9, ras.RES_STS_10,\r\n  ras.RES_CTRL_MODE, ras.RES_PROC_MODE, ras.LAST_RECIPE_ID, ras.PROC_COUNT,\r\n  ras.LAST_START_TIME, ras.LAST_END_TIME, ras.LAST_DOWN_TIME,\r\n  ras.LAST_EVENT_ID, ras.LAST_EVENT_TIME, ras.RES_SHORT_DESC,\r\n\r\n  port.PORT_ID,\r\n  port.PORT_SEQ,\r\n  port.PORT_DESC,\r\n  port.TRS_STATE,\r\n  port.ASC_STATE,\r\n  port.ASC_OBJ_ID,\r\n  port.ACC_STATE,\r\n  port.RSV_STATE,\r\n  port.RSV_OBJ_ID,\r\n  port.LOT_ID,\r\n  port.CRR_ID,\r\n  port.PORT_TYPE,\r\n  port.LAST_HIST_SEQ,\r\n  port.CREATE_USER_ID  AS PORT_CREATE_USER_ID,\r\n  port.CREATE_TIME     AS PORT_CREATE_TIME,\r\n  port.UPDATE_USER_ID  AS PORT_UPDATE_USER_ID,\r\n  port.UPDATE_TIME     AS PORT_UPDATE_TIME\r\n\r\nFROM MRASRESDEF ras\r\nLEFT JOIN MRASPOTDEF port\r\n  ON port.RES_ID = ras.RES_ID\r\nORDER BY ras.RES_ID, port.PORT_SEQ\r\n";


    }
}
