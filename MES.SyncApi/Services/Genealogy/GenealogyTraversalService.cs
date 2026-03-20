using MES.Dashboard.Application.Operations.Genealogy.Contracts;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyTraversalService(
    IGenealogyInputResolutionService inputResolutionService,
    IGenealogyQueryService queryService,
    IGenealogyEnrichmentService enrichmentService,
    ILogger<GenealogyTraversalService> logger) : IGenealogyTraversalService
{
    public const string ContextName = GenealogyServiceContexts.Traversal;

    private const string AssemblyStopOperId = "11010";
    private const string PanelLinkOperId = "21040";
    private static readonly Regex SystemLotPattern = new(@".+#S\d+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public Task ValidateRequestAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken)
    {
        return inputResolutionService.ValidateRequestAsync(request, cancellationToken);
    }

    public async Task<LotGenealogyTreeResponse> BuildTreeAsync(LotGenealogySearchRequest request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var effectiveMaxDepth = request.MaxDepth is > 0
            ? request.MaxDepth
            : LotGenealogySearchRequest.DefaultMaxDepth;
        var resolveResponse = await inputResolutionService.ResolveAsync(request, cancellationToken);

        if (string.IsNullOrWhiteSpace(resolveResponse.ResolvedLotId))
        {
            stopwatch.Stop();
            logger.LogWarning(
                "Genealogy tree request resolved no root lot. SearchType={SearchType} SearchValue={SearchValue} DurationMs={DurationMs}",
                request.SearchType,
                request.SearchValue,
                stopwatch.ElapsedMilliseconds);

            return new LotGenealogyTreeResponse
            {
                SearchType = resolveResponse.SearchType,
                SearchValue = resolveResponse.SearchValue,
                ResolvedLotId = resolveResponse.ResolvedLotId,
                ResolvedOperId = resolveResponse.ResolvedOperId,
                ResolvedCustomerId = resolveResponse.ResolvedCustomerId,
                Warnings = resolveResponse.Warnings
            };
        }

        var responseWarnings = new List<LotGenealogyWarningDto>(resolveResponse.Warnings);
        var visitedEdges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var activePathNodeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var root = await BuildNodeAsync(
            resolveResponse.ResolvedLotId,
            resolveResponse.ResolvedOperId,
            relationshipToParent: null,
            depth: 0,
            maxDepth: effectiveMaxDepth,
            visitedEdges,
            activePathNodeKeys,
            responseWarnings,
            cancellationToken);

        root = NormalizeTreeForDisplay(root, responseWarnings);

        var response = new LotGenealogyTreeResponse
        {
            SearchType = resolveResponse.SearchType,
            SearchValue = resolveResponse.SearchValue,
            ResolvedLotId = resolveResponse.ResolvedLotId,
            ResolvedOperId = resolveResponse.ResolvedOperId,
            ResolvedCustomerId = resolveResponse.ResolvedCustomerId,
            Warnings = responseWarnings,
            Tree = root
        };

        await enrichmentService.EnrichAsync(response, request.IncludeTimeline, cancellationToken);
        stopwatch.Stop();
        logger.LogInformation(
            "Genealogy tree built. SearchType={SearchType} SearchValue={SearchValue} ResolvedLotId={ResolvedLotId} NodeCount={NodeCount} WarningCount={WarningCount} DurationMs={DurationMs}",
            request.SearchType,
            request.SearchValue,
            response.ResolvedLotId,
            CountNodes(response.Tree),
            response.Warnings.Count,
            stopwatch.ElapsedMilliseconds);

        return response;
    }

    private LotGenealogyNodeDto NormalizeTreeForDisplay(
        LotGenealogyNodeDto node,
        List<LotGenealogyWarningDto> responseWarnings)
    {
        var normalizedChildren = new List<LotGenealogyNodeDto>();

        foreach (var child in node.Children)
        {
            var normalizedChild = NormalizeTreeForDisplay(child, responseWarnings);
            if (IsSystemLot(normalizedChild.LotId))
            {
                logger.LogDebug(
                    "Genealogy display normalization suppressing system lot. SystemLotId={SystemLotId} VisibleChildLotId={VisibleChildLotId} CollapsedParentCount={CollapsedParentCount}",
                    normalizedChild.LotId,
                    node.LotId,
                    normalizedChild.Children.Count);

                AddWarningOnce(
                    responseWarnings,
                    GenealogyWarningCode.None,
                    $"System lot '{normalizedChild.LotId}' was suppressed from the tree view.");

                foreach (var collapsedParent in normalizedChild.Children)
                {
                    normalizedChildren.Add(BuildCollapsedParentNode(node, normalizedChild, collapsedParent));
                }

                continue;
            }

            normalizedChildren.Add(normalizedChild);
        }

        node.Children = MergeDuplicateChildren(normalizedChildren);
        return node;
    }

    private static List<LotGenealogyNodeDto> MergeDuplicateChildren(List<LotGenealogyNodeDto> children)
    {
        var merged = new List<LotGenealogyNodeDto>();

        foreach (var child in children)
        {
            var existing = merged.FirstOrDefault(candidate => string.Equals(candidate.NodeId, child.NodeId, StringComparison.Ordinal));
            if (existing is null)
            {
                child.Children = MergeDuplicateChildren(child.Children);
                merged.Add(child);
                continue;
            }

            existing.Children = MergeDuplicateChildren(existing.Children.Concat(child.Children).ToList());
            existing.RelationshipToParent = MergeRelationship(existing.RelationshipToParent, child.RelationshipToParent);
        }

        return merged;
    }

    private static LotGenealogyEdgeDto? MergeRelationship(LotGenealogyEdgeDto? current, LotGenealogyEdgeDto? incoming)
    {
        if (current is null)
        {
            return incoming;
        }

        if (incoming is null)
        {
            return current;
        }

        return new LotGenealogyEdgeDto
        {
            ParentLotId = current.ParentLotId,
            ChildLotId = current.ChildLotId,
            ParentOperId = current.ParentOperId,
            ChildOperId = current.ChildOperId,
            RelationshipSource = current.RelationshipSource <= incoming.RelationshipSource ? current.RelationshipSource : incoming.RelationshipSource,
            EventType = current.EventType != GenealogyEventType.Link ? current.EventType : incoming.EventType,
            DisplayLabel = !string.IsNullOrWhiteSpace(current.DisplayLabel) ? current.DisplayLabel : incoming.DisplayLabel,
            IsInferred = current.IsInferred || incoming.IsInferred,
            IsRework = current.IsRework || incoming.IsRework,
            IsRepeatedLot = current.IsRepeatedLot || incoming.IsRepeatedLot,
            Warnings = current.Warnings
                .Concat(incoming.Warnings)
                .GroupBy(warning => $"{warning.Code}|{warning.Message}", StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList()
        };
    }

    private static LotGenealogyNodeDto BuildCollapsedParentNode(
        LotGenealogyNodeDto visibleChildNode,
        LotGenealogyNodeDto systemLotNode,
        LotGenealogyNodeDto collapsedParent)
    {
        var systemEdge = systemLotNode.RelationshipToParent;
        var parentEdge = collapsedParent.RelationshipToParent;

        var collapsedWarnings = new List<LotGenealogyWarningDto>();
        if (parentEdge is not null)
        {
            collapsedWarnings.AddRange(parentEdge.Warnings);
        }

        if (systemEdge is not null)
        {
            collapsedWarnings.AddRange(systemEdge.Warnings);
        }

        collapsedWarnings.Add(new LotGenealogyWarningDto
        {
            Code = GenealogyWarningCode.None,
            Message = $"System lot '{systemLotNode.LotId}' was suppressed between '{collapsedParent.LotId}' and '{visibleChildNode.LotId}'."
        });

        collapsedParent.RelationshipToParent = new LotGenealogyEdgeDto
        {
            ParentLotId = collapsedParent.LotId,
            ChildLotId = visibleChildNode.LotId,
            ParentOperId = collapsedParent.OperId,
            ChildOperId = visibleChildNode.OperId,
            RelationshipSource = parentEdge?.RelationshipSource ?? systemEdge?.RelationshipSource ?? GenealogyRelationshipSource.Direct,
            EventType = parentEdge?.EventType ?? systemEdge?.EventType ?? GenealogyEventType.Link,
            DisplayLabel = BuildDisplayLabel(
                parentEdge?.EventType ?? systemEdge?.EventType ?? GenealogyEventType.Link,
                (parentEdge?.IsInferred ?? false) || (systemEdge?.IsInferred ?? false)),
            IsInferred = (parentEdge?.IsInferred ?? false) || (systemEdge?.IsInferred ?? false),
            IsRework = (parentEdge?.IsRework ?? false) || (systemEdge?.IsRework ?? false),
            IsRepeatedLot = (parentEdge?.IsRepeatedLot ?? false) || (systemEdge?.IsRepeatedLot ?? false),
            Warnings = collapsedWarnings
                .GroupBy(warning => $"{warning.Code}|{warning.Message}", StringComparer.Ordinal)
                .Select(group => group.First())
                .ToList()
        };

        return collapsedParent;
    }

    private async Task<LotGenealogyNodeDto> BuildNodeAsync(
        string lotId,
        string? operId,
        LotGenealogyEdgeDto? relationshipToParent,
        int depth,
        int? maxDepth,
        HashSet<string> visitedEdges,
        HashSet<string> activePathNodeKeys,
        List<LotGenealogyWarningDto> responseWarnings,
        CancellationToken cancellationToken)
    {
        var nodeStopwatch = Stopwatch.StartNew();
        logger.LogDebug(
            "Genealogy traversal entering node. LotId={LotId} OperId={OperId} Depth={Depth} MaxDepth={MaxDepth}",
            lotId,
            operId,
            depth,
            maxDepth);

        var snapshot = await queryService.GetLotSnapshotAsync(lotId, operId, cancellationToken)
            ?? new GenealogyLotSnapshot
            {
                LotId = lotId,
                OperId = operId
            };

        logger.LogDebug(
            "Genealogy traversal snapshot loaded. LotId={LotId} OperId={OperId} Depth={Depth} Stage={Stage} Qty2={Qty2}",
            snapshot.LotId,
            snapshot.OperId,
            depth,
            snapshot.Stage,
            snapshot.Qty2);

        var node = CreateNode(snapshot, relationshipToParent);
        var nodeKey = CreateNodeKey(snapshot.LotId, operId ?? snapshot.OperId);
        if (!activePathNodeKeys.Add(nodeKey))
        {
            AddWarningOnce(
                responseWarnings,
                GenealogyWarningCode.RepeatedLotIdDetected,
                $"Genealogy path recursion detected for lot '{snapshot.LotId}' at operation '{operId ?? snapshot.OperId ?? string.Empty}'.");
            logger.LogDebug(
                "Genealogy traversal skipped recursive node path. LotId={LotId} RequestedOperId={RequestedOperId} SnapshotOperId={SnapshotOperId} Depth={Depth}",
                lotId,
                operId,
                snapshot.OperId,
                depth);

            return node;
        }
        try
        {
            if (ShouldStop(snapshot, depth, maxDepth, responseWarnings))
            {
                nodeStopwatch.Stop();
                logger.LogDebug(
                    "Genealogy traversal stopped at node. LotId={LotId} OperId={OperId} Depth={Depth} ChildCount={ChildCount} DurationMs={DurationMs}",
                    node.LotId,
                    node.OperId,
                    depth,
                    node.Children.Count,
                    nodeStopwatch.ElapsedMilliseconds);
                return node;
            }

            var candidates = await queryService.GetParentCandidatesAsync(snapshot, cancellationToken);
            logger.LogDebug(
                "Genealogy traversal candidates loaded. LotId={LotId} OperId={OperId} Depth={Depth} CandidateCount={CandidateCount}",
                snapshot.LotId,
                snapshot.OperId,
                depth,
                candidates.Count);

            foreach (var candidate in candidates)
            {
                logger.LogDebug(
                    "Genealogy traversal processing candidate. ChildLotId={ChildLotId} ChildOperId={ChildOperId} ParentLotId={ParentLotId} ParentOperId={ParentOperId} Depth={Depth} Source={Source} EventType={EventType}",
                    snapshot.LotId,
                    snapshot.OperId,
                    candidate.ParentLotId,
                    candidate.ParentOperId,
                    depth,
                    candidate.RelationshipSource,
                    candidate.EventType);

                var edgeKey = $"{candidate.ParentLotId}|{candidate.ParentOperId}|{snapshot.LotId}|{snapshot.OperId}";
                if (!visitedEdges.Add(edgeKey))
                {
                    AddWarningOnce(
                        responseWarnings,
                        GenealogyWarningCode.RepeatedLotIdDetected,
                        $"Repeated genealogy edge detected for lot '{snapshot.LotId}' and parent '{candidate.ParentLotId}'.");
                    logger.LogDebug(
                        "Genealogy traversal skipped repeated edge. ChildLotId={ChildLotId} ChildOperId={ChildOperId} ParentLotId={ParentLotId} ParentOperId={ParentOperId} Depth={Depth}",
                        snapshot.LotId,
                        snapshot.OperId,
                        candidate.ParentLotId,
                        candidate.ParentOperId,
                        depth);
                    continue;
                }

                var parentNodeKey = CreateNodeKey(candidate.ParentLotId, candidate.ParentOperId);
                if (activePathNodeKeys.Contains(parentNodeKey))
                {
                    AddWarningOnce(
                        responseWarnings,
                        GenealogyWarningCode.RepeatedLotIdDetected,
                        $"Genealogy branch would revisit lot '{candidate.ParentLotId}' at operation '{candidate.ParentOperId ?? string.Empty}'.");
                    logger.LogDebug(
                        "Genealogy traversal skipped candidate due to active path revisit. ChildLotId={ChildLotId} ChildOperId={ChildOperId} ParentLotId={ParentLotId} ParentOperId={ParentOperId} Depth={Depth}",
                        snapshot.LotId,
                        snapshot.OperId,
                        candidate.ParentLotId,
                        candidate.ParentOperId,
                        depth);
                    continue;
                }

                var edgeWarnings = BuildEdgeWarnings(candidate);
                foreach (var warning in edgeWarnings)
                {
                    AddWarningOnce(responseWarnings, warning.Code, warning.Message);
                }

                var childNode = await BuildNodeAsync(
                    candidate.ParentLotId,
                    candidate.ParentOperId,
                    new LotGenealogyEdgeDto
                    {
                        ParentLotId = candidate.ParentLotId,
                        ChildLotId = snapshot.LotId,
                    ParentOperId = candidate.ParentOperId ?? string.Empty,
                    ChildOperId = snapshot.OperId ?? candidate.ChildOperId ?? string.Empty,
                    RelationshipSource = candidate.RelationshipSource,
                    EventType = candidate.EventType,
                    DisplayLabel = BuildDisplayLabel(candidate.EventType, candidate.IsInferred),
                    IsInferred = candidate.IsInferred,
                    IsRework = candidate.IsRework,
                    Warnings = edgeWarnings
                },
                    depth + 1,
                    maxDepth,
                    visitedEdges,
                    activePathNodeKeys,
                    responseWarnings,
                    cancellationToken);

                node.Children.Add(childNode);
            }

            nodeStopwatch.Stop();
            logger.LogDebug(
                "Genealogy traversal leaving node. LotId={LotId} OperId={OperId} Depth={Depth} ChildCount={ChildCount} DurationMs={DurationMs}",
                node.LotId,
                node.OperId,
                depth,
                node.Children.Count,
                nodeStopwatch.ElapsedMilliseconds);

            return node;
        }
        finally
        {
            activePathNodeKeys.Remove(nodeKey);
        }
    }

    private static bool ShouldStop(
        GenealogyLotSnapshot snapshot,
        int depth,
        int? maxDepth,
        List<LotGenealogyWarningDto> warnings)
    {
        if (maxDepth.HasValue && depth >= maxDepth.Value)
        {
            AddWarningOnce(
                warnings,
                GenealogyWarningCode.GenealogyIncomplete,
                $"Genealogy traversal stopped at max depth {maxDepth.Value}.");
            return true;
        }

        return string.Equals(snapshot.OperId, AssemblyStopOperId, StringComparison.OrdinalIgnoreCase);
    }

    private static LotGenealogyNodeDto CreateNode(GenealogyLotSnapshot snapshot, LotGenealogyEdgeDto? relationshipToParent)
    {
        return new LotGenealogyNodeDto
        {
            NodeId = $"{snapshot.LotId}|{snapshot.OperId ?? string.Empty}",
            LotId = snapshot.LotId,
            LotType = snapshot.LotType ?? string.Empty,
            Product = snapshot.Product ?? string.Empty,
            Stage = snapshot.Stage ?? string.Empty,
            OperId = snapshot.OperId ?? string.Empty,
            OperName = string.Empty,
            Quantity = new LotGenealogyQuantityDto
            {
                Qty1 = snapshot.Qty1,
                Qty2 = snapshot.Qty2,
                Qty3 = snapshot.Qty3,
                StartQty2 = snapshot.StartQty2
            },
            RelationshipToParent = relationshipToParent
        };
    }

    private static List<LotGenealogyWarningDto> BuildEdgeWarnings(GenealogyParentCandidate candidate)
    {
        var warnings = new List<LotGenealogyWarningDto>();

        if (candidate.IsInferred)
        {
            warnings.Add(new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.RelationshipInferred,
                Message = $"Relationship inferred from current tables via {candidate.Evidence}."
            });
        }

        if (candidate.IsRework)
        {
            warnings.Add(new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.ReworkBranchDetected,
                Message = $"Rework branch detected for lot '{candidate.ChildLotId}'."
            });
        }

        if (string.Equals(candidate.ChildOperId, PanelLinkOperId, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(candidate.ParentOperId, PanelLinkOperId, StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add(new LotGenealogyWarningDto
            {
                Code = GenealogyWarningCode.None,
                Message = $"Panel-to-assembly linkage traversed at operation {PanelLinkOperId}."
            });
        }

        return warnings;
    }

    private static void AddWarningOnce(List<LotGenealogyWarningDto> warnings, GenealogyWarningCode code, string message)
    {
        if (warnings.Any(existing => existing.Code == code && string.Equals(existing.Message, message, StringComparison.Ordinal)))
        {
            return;
        }

        warnings.Add(new LotGenealogyWarningDto
        {
            Code = code,
            Message = message
        });
    }

    private static int CountNodes(LotGenealogyNodeDto? node)
    {
        if (node is null)
        {
            return 0;
        }

        return 1 + node.Children.Sum(CountNodes);
    }

    private static string CreateNodeKey(string lotId, string? operId)
    {
        return $"{lotId.Trim()}|{operId?.Trim()}";
    }

    private static bool IsSystemLot(string lotId)
    {
        return !string.IsNullOrWhiteSpace(lotId) && SystemLotPattern.IsMatch(lotId.Trim());
    }

    private static string BuildDisplayLabel(GenealogyEventType eventType, bool isInferred)
    {
        var label = eventType switch
        {
            GenealogyEventType.Split => "SPLIT",
            GenealogyEventType.Combine => "COMBINE",
            GenealogyEventType.Merge => "MERGE",
            GenealogyEventType.Rework => "REWORK",
            GenealogyEventType.Adapt => "ADAPT",
            GenealogyEventType.PnpLink => "PNP LINK",
            GenealogyEventType.Inferred => "INFERRED",
            GenealogyEventType.Link => "LINK",
            _ => eventType.ToString().ToUpperInvariant()
        };

        return isInferred && eventType is not GenealogyEventType.Inferred ? $"{label}*" : label;
    }
}
