using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Application.Operations.Contracts;

namespace MES.Dashboard.Infrastructure.Oracle;

public sealed class WipQueryService : IWipQueryService
{
    public const string ContextName = OracleServiceContexts.WipTracking;

    public Task<List<WipRow>> GetWipAsync()
    {
        var result = new List<WipRow>
        {
            new()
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
            },
            new()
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
            }
        };

        return Task.FromResult(result);
    }
}
