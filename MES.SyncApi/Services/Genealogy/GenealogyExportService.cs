using System.Text;
using MES.Dashboard.Application.Operations.Genealogy.Contracts;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyExportService(
    IGenealogyTraversalService traversalService,
    ILogger<GenealogyExportService> logger) : IGenealogyExportService
{
    public const string ContextName = GenealogyServiceContexts.Export;

    private static readonly string[] CsvHeaders =
    [
        "SearchType",
        "SearchValue",
        "ResolvedLotId",
        "ParentLotId",
        "ChildLotId",
        "ParentOperId",
        "ChildOperId",
        "ParentOperName",
        "ChildOperName",
        "RelationshipEventType",
        "RelationshipSource",
        "IsInferred",
        "IsRework",
        "IsRepeatedLot",
        "ParentQty1",
        "ParentQty2",
        "ParentStartQty2",
        "ParentLossQty",
        "ChildQty1",
        "ChildQty2",
        "ChildStartQty2",
        "ChildLossQty",
        "PanelOrSubPanelIds",
        "ReelIds",
        "BoxIds",
        "Warnings"
    ];

    public Task ValidateRequestAsync(LotGenealogyExportRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.SearchValue))
        {
            throw new InvalidOperationException("Search value is required.");
        }

        if (request.MaxDepth is <= 0)
        {
            throw new InvalidOperationException("MaxDepth must be greater than zero when specified.");
        }

        return Task.CompletedTask;
    }

    public async Task<byte[]> ExportCsvAsync(LotGenealogyExportRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(request, cancellationToken);
        var stopwatch = Stopwatch.StartNew();

        var treeResponse = await traversalService.BuildTreeAsync(
            new LotGenealogySearchRequest
            {
                SearchType = request.SearchType,
                SearchValue = request.SearchValue,
                IncludeTimeline = false,
                IncludeLoss = request.IncludeLoss,
                IncludeRework = request.IncludeRework,
                MaxDepth = request.MaxDepth is > 0
                    ? request.MaxDepth
                    : LotGenealogySearchRequest.DefaultMaxDepth
            },
            cancellationToken);

        var rows = new List<LotGenealogyExportRowDto>();
        if (treeResponse.Tree is not null)
        {
            FlattenEdges(
                treeResponse.Tree,
                treeResponse.SearchType,
                treeResponse.SearchValue,
                treeResponse.ResolvedLotId ?? string.Empty,
                treeResponse.Warnings,
                rows);
        }

        var bytes = Encoding.UTF8.GetBytes(BuildCsv(rows));
        stopwatch.Stop();
        logger.LogInformation(
            "Genealogy export generated. SearchType={SearchType} SearchValue={SearchValue} ResolvedLotId={ResolvedLotId} RowCount={RowCount} ByteCount={ByteCount} DurationMs={DurationMs}",
            request.SearchType,
            request.SearchValue,
            treeResponse.ResolvedLotId,
            rows.Count,
            bytes.Length,
            stopwatch.ElapsedMilliseconds);
        return bytes;
    }

    private static void FlattenEdges(
        LotGenealogyNodeDto childNode,
        GenealogySearchType searchType,
        string searchValue,
        string resolvedLotId,
        IReadOnlyList<LotGenealogyWarningDto> responseWarnings,
        List<LotGenealogyExportRowDto> rows)
    {
        foreach (var parentNode in childNode.Children)
        {
            var relationship = parentNode.RelationshipToParent;
            if (relationship is not null)
            {
                rows.Add(new LotGenealogyExportRowDto
                {
                    SearchType = searchType.ToString(),
                    SearchValue = searchValue,
                    ResolvedLotId = resolvedLotId,
                    ParentLotId = parentNode.LotId,
                    ChildLotId = childNode.LotId,
                    ParentOperId = parentNode.OperId,
                    ChildOperId = childNode.OperId,
                    ParentOperName = parentNode.OperName,
                    ChildOperName = childNode.OperName,
                    RelationshipEventType = relationship.EventType.ToString(),
                    RelationshipSource = relationship.RelationshipSource.ToString(),
                    IsInferred = relationship.IsInferred,
                    IsRework = relationship.IsRework,
                    IsRepeatedLot = relationship.IsRepeatedLot,
                    ParentQty1 = parentNode.Quantity.Qty1,
                    ParentQty2 = parentNode.Quantity.Qty2,
                    ParentStartQty2 = parentNode.Quantity.StartQty2,
                    ParentLossQty = parentNode.Quantity.LossQty,
                    ChildQty1 = childNode.Quantity.Qty1,
                    ChildQty2 = childNode.Quantity.Qty2,
                    ChildStartQty2 = childNode.Quantity.StartQty2,
                    ChildLossQty = childNode.Quantity.LossQty,
                    PanelOrSubPanelIds = string.Join(" | ", childNode.PanelOrSubPanelIds),
                    ReelIds = string.Join(" | ", childNode.ReelIds),
                    BoxIds = string.Join(" | ", childNode.BoxIds),
                    Warnings = BuildWarningsColumn(responseWarnings, relationship.Warnings)
                });
            }

            FlattenEdges(parentNode, searchType, searchValue, resolvedLotId, responseWarnings, rows);
        }
    }

    private static string BuildWarningsColumn(
        IReadOnlyList<LotGenealogyWarningDto> responseWarnings,
        IReadOnlyList<LotGenealogyWarningDto> edgeWarnings)
    {
        return string.Join(
            " | ",
            responseWarnings
                .Concat(edgeWarnings)
                .Select(warning => warning.Message)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .Distinct(StringComparer.Ordinal));
    }

    private static string BuildCsv(IReadOnlyList<LotGenealogyExportRowDto> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(",", CsvHeaders));

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(",",
                Escape(row.SearchType),
                Escape(row.SearchValue),
                Escape(row.ResolvedLotId),
                Escape(row.ParentLotId),
                Escape(row.ChildLotId),
                Escape(row.ParentOperId),
                Escape(row.ChildOperId),
                Escape(row.ParentOperName),
                Escape(row.ChildOperName),
                Escape(row.RelationshipEventType),
                Escape(row.RelationshipSource),
                Escape(row.IsInferred),
                Escape(row.IsRework),
                Escape(row.IsRepeatedLot),
                Escape(row.ParentQty1),
                Escape(row.ParentQty2),
                Escape(row.ParentStartQty2),
                Escape(row.ParentLossQty),
                Escape(row.ChildQty1),
                Escape(row.ChildQty2),
                Escape(row.ChildStartQty2),
                Escape(row.ChildLossQty),
                Escape(row.PanelOrSubPanelIds),
                Escape(row.ReelIds),
                Escape(row.BoxIds),
                Escape(row.Warnings)));
        }

        return builder.ToString();
    }

    private static string Escape(object? value)
    {
        var text = value switch
        {
            null => string.Empty,
            IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            _ => value.ToString() ?? string.Empty
        };

        if (text.Contains('"'))
        {
            text = text.Replace("\"", "\"\"");
        }

        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{text}\"" : text;
    }
}
