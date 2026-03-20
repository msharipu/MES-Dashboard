using MES.SyncApi.Services.Genealogy;

namespace MES.SyncApi.Tests;

public sealed class GenealogyContextTests
{
    [Fact]
    public void GenealogyServices_ExposeSubContextNames()
    {
        Assert.Equal("Genealogy", GenealogyServiceContexts.Genealogy);
        Assert.Equal("Traversal", GenealogyTraversalService.ContextName);
        Assert.Equal("Query", GenealogyQueryService.ContextName);
        Assert.Equal("Input Resolution", GenealogyInputResolutionService.ContextName);
        Assert.Equal("Enrichment", GenealogyEnrichmentService.ContextName);
        Assert.Equal("Export", GenealogyExportService.ContextName);
    }
}
