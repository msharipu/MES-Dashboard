using MES.Dashboard.Application.Operations.Contracts;
using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.Dashboard.Application.Tests;

public sealed class BoundedContextTests
{
    [Fact]
    public void OperationalDashboardContracts_ExposeContextNames()
    {
        Assert.Equal("Operational Dashboard", OperationsBoundedContexts.OperationalDashboard);
        Assert.Equal("WIP Tracking", WipRow.ContextName);
        Assert.Equal("Tool Utilization", MesTool.ContextName);
        Assert.Equal("CEIS Logs", CeisLogRow.ContextName);
        Assert.Equal("CEIS Message Logs", CeisMsgLog.ContextName);
        Assert.Equal("Tool Utilization", PortDetail.ContextName);
    }

    [Fact]
    public void GenealogyContracts_ExposeContextNames()
    {
        Assert.Equal("Genealogy", GenealogyBoundedContexts.Genealogy);
        Assert.Equal("Genealogy", LotGenealogySearchRequest.ContextName);
        Assert.Equal("Genealogy", LotGenealogyTreeResponse.ContextName);
        Assert.Equal("Genealogy", LotGenealogyNodeDto.ContextName);
        Assert.Equal("Genealogy", LotGenealogyExportRowDto.ContextName);
    }
}
