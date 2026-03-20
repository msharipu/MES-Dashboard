using MES.Dashboard.Infrastructure.Oracle;

namespace MES.Dashboard.Application.Tests;

public sealed class OperationalDashboardContextTests
{
    [Fact]
    public void OracleServices_ExposeOperationalContextNames()
    {
        Assert.Equal("Operational Dashboard", OracleServiceContexts.OperationalDashboard);
        Assert.Equal("WIP Tracking", WipQueryService.ContextName);
        Assert.Equal("Tool Utilization", ToolQueryService.ContextName);
    }
}
