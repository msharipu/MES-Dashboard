using MES.Dashboard.Application.Operations.Genealogy.Contracts;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyEnrichmentService(
    IGenealogyQueryService queryService,
    ILogger<GenealogyEnrichmentService> logger) : IGenealogyEnrichmentService
{
    public const string ContextName = GenealogyServiceContexts.Enrichment;

    public async Task EnrichAsync(LotGenealogyTreeResponse response, bool includeTimeline, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var stopwatch = Stopwatch.StartNew();

        if (response.Tree is null)
        {
            response.TimelineSections = new List<LotGenealogyTimelineSectionDto>();
            stopwatch.Stop();
            logger.LogInformation("Genealogy enrichment skipped because the tree was empty. DurationMs={DurationMs}", stopwatch.ElapsedMilliseconds);
            return;
        }

        var operationNameCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var timelineSections = new List<LotGenealogyTimelineSectionDto>();

        await EnrichNodeAsync(response.Tree, includeTimeline, operationNameCache, timelineSections, cancellationToken);

        response.TimelineSections = timelineSections
            .OrderBy(section => section.LotId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(section => section.OperId, StringComparer.OrdinalIgnoreCase)
            .ToList();
        stopwatch.Stop();
        logger.LogInformation(
            "Genealogy enrichment completed. ResolvedLotId={ResolvedLotId} TimelineIncluded={IncludeTimeline} TimelineSectionCount={TimelineSectionCount} DurationMs={DurationMs}",
            response.ResolvedLotId,
            includeTimeline,
            response.TimelineSections.Count,
            stopwatch.ElapsedMilliseconds);
    }

    private async Task EnrichNodeAsync(
        LotGenealogyNodeDto node,
        bool includeTimeline,
        Dictionary<string, string> operationNameCache,
        List<LotGenealogyTimelineSectionDto> timelineSections,
        CancellationToken cancellationToken)
    {
        var nodeStopwatch = Stopwatch.StartNew();
        logger.LogDebug(
            "Genealogy enrichment entering node. LotId={LotId} OperId={OperId} IncludeTimeline={IncludeTimeline}",
            node.LotId,
            node.OperId,
            includeTimeline);

        node.OperName = await ResolveOperationNameAsync(node.OperId, operationNameCache, cancellationToken) ?? string.Empty;
        node.Quantity.LossQty = await queryService.GetLossQtyAsync(node.LotId, node.OperId, cancellationToken);
        node.PanelOrSubPanelIds = (await queryService.GetPanelOrSubPanelIdsAsync(node.LotId, cancellationToken)).ToList();
        node.ReelIds = (await queryService.GetReelIdsAsync(node.LotId, cancellationToken)).ToList();
        node.BoxIds = (await queryService.GetBoxIdsAsync(node.LotId, cancellationToken)).ToList();

        logger.LogDebug(
            "Genealogy enrichment identifiers loaded. LotId={LotId} OperId={OperId} LossQty={LossQty} PanelCount={PanelCount} ReelCount={ReelCount} BoxCount={BoxCount}",
            node.LotId,
            node.OperId,
            node.Quantity.LossQty,
            node.PanelOrSubPanelIds.Count,
            node.ReelIds.Count,
            node.BoxIds.Count);

        if (includeTimeline)
        {
            var entries = (await queryService.GetTimelineEntriesAsync(node.LotId, node.OperId, cancellationToken)).ToList();
            logger.LogDebug(
                "Genealogy enrichment timeline loaded. LotId={LotId} OperId={OperId} EntryCount={EntryCount}",
                node.LotId,
                node.OperId,
                entries.Count);

            foreach (var entry in entries)
            {
                entry.OperName = await ResolveOperationNameAsync(entry.OperId, operationNameCache, cancellationToken) ?? string.Empty;
            }

            timelineSections.Add(new LotGenealogyTimelineSectionDto
            {
                NodeId = node.NodeId,
                LotId = node.LotId,
                OperId = node.OperId,
                OperName = node.OperName,
                Entries = entries
            });
        }

        foreach (var child in node.Children)
        {
            await EnrichNodeAsync(child, includeTimeline, operationNameCache, timelineSections, cancellationToken);
        }

        nodeStopwatch.Stop();
        logger.LogDebug(
            "Genealogy enrichment leaving node. LotId={LotId} OperId={OperId} TimelineIncluded={IncludeTimeline} TimelineSectionCount={TimelineSectionCount} DurationMs={DurationMs}",
            node.LotId,
            node.OperId,
            includeTimeline,
            timelineSections.Count,
            nodeStopwatch.ElapsedMilliseconds);
    }

    private async Task<string?> ResolveOperationNameAsync(
        string operId,
        Dictionary<string, string> operationNameCache,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(operId))
        {
            return null;
        }

        if (operationNameCache.TryGetValue(operId, out var cachedName))
        {
            return cachedName;
        }

        var resolvedName = await queryService.GetOperationNameAsync(operId, cancellationToken) ?? string.Empty;
        operationNameCache[operId] = resolvedName;
        return resolvedName;
    }
}
