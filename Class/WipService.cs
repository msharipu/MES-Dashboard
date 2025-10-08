using Microsoft.Maui.Controls;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
//using Windows.Media.Capture;

namespace MauiApp1
{
    public class WipService
    {
        private readonly IMesRepository _repo;
        public WipService(IMesRepository repo) => _repo = repo;

        //public Task<List<WipRow>> GetWipAsync() =>
        //    _repo.QueryAsync(
        //        @"SELECT LOT_ID, PRODUCT, TYPE, AREA, OPERATION, STEP, TOOL_ID, QTY, STATUS, START_TIME
        //      FROM MES_WIP_VIEW",
        //        null,
        //        r => new WipRow
        //        {
        //            LotId = r["LOT_ID"].ToString()!,
        //            Product = r["PRODUCT"].ToString()!,
        //            Type = r["TYPE"].ToString()!,
        //            Area = r["AREA"].ToString()!,
        //            Operation = r["OPERATION"].ToString()!,
        //            Step = r["STEP"].ToString()!,
        //            ToolId = r["TOOL_ID"].ToString()!,
        //            Qty = Convert.ToInt32(r["QTY"]),
        //            Status = r["STATUS"].ToString()!,
        //            StartTime = Convert.ToDateTime(r["START_TIME"])
        //        });

        //return test data for WIP
        //public Task<List<WipRow>> GetWipAsync()
        //{

        //    List<WipRow> wipRows = new List<WipRow>
        //    {
        //        CreateTestWipRow(),
        //        CreateTestWipRow(),
        //        CreateTestWipRow()
        //    };

        //    return wipRows;
        //}

        public async Task<List<WipRow>> GetWipAsync()
        {
            // Replace this with your real DB or CSV load
            //await Task.Delay(100); // Simulate async DB call
            var result = new List<WipRow>();

            result.Add(new WipRow
            {
                LotId = "LOT12345",
                Product = "ProductA",
                Type = "Type1",
                Area = "Area1",
                Operation = "Operation1",
                Step = "Step1",
                ToolId = "Tool1",
                Qty = 100,
                Status = "InProgress",
                StartTime = DateTime.Now.AddHours(-2)
            });
            result.Add(new WipRow
            {
                LotId = "LOT67890",
                Product = "ProductB",
                Type = "Type2",
                Area = "Area2",
                Operation = "Operation2",
                Step = "Step2",
                ToolId = "Tool2",
                Qty = 200,
                Status = "Completed",
                StartTime = DateTime.Now.AddHours(-1)
            });

            return result;
        }


        // --- Model & Service (sample) ---
    //    public class WipRow
    //    {
    //        public string LotId { get; set; } = "";
    //        public string Product { get; set; } = "";
    //        public string Type { get; set; } = "";     // maps your RES_TYPE or product family
    //        public string Area { get; set; } = "";
    //        public string Operation { get; set; } = "";
    //        public string Step { get; set; } = "";
    //        public string ToolId { get; set; } = "";
    //        public int Qty { get; set; }
    //        public string Status { get; set; } = "";   // RUN/WAIT/HOLD/DONE
    //        public DateTime StartTime { get; set; }
    //    }

    //    public class WipService
    //    {
    //        // Plug in your Oracle query here
    //        public async Task<List<WipRow>> GetWipAsync()
    //        {
    //            await Task.Delay(80); // simulate latency
    //                                  // return live data; below is sample
    //            return new List<WipRow>
    //{
    //  new() { LotId="L240801-01", Product="ABC123", Type="BUMP", Area="C1A", Operation="ETCH", Step="ET-120", ToolId="ET201", Qty=25, Status="RUN",  StartTime=DateTime.Now.AddHours(-3) },
    //  new() { LotId="L240802-08", Product="DEF456", Type="SORT", Area="C1B", Operation="OVN",  Step="OV-090", ToolId="OVN03", Qty=25, Status="WAIT", StartTime=DateTime.Now.AddHours(-1) },
    //  new() { LotId="L240803-05", Product="GHI789", Type="BUMP", Area="C1C", Operation="PLATE",Step="PL-210", ToolId="PL101", Qty=25, Status="HOLD", StartTime=DateTime.Now.AddHours(-26) },
    //};
    //        }
    //    }
    }


    public class WipRow
    {
        public string LotId { get; set; } = string.Empty;
        public string Product { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string Operation { get; set; } = string.Empty;
        public string Step { get; set; } = string.Empty;
        public string ToolId { get; set; } = string.Empty;
        public int Qty { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
    }
}
