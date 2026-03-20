using System.Data;
using System.Globalization;
using MES.Dashboard.Application.Operations.Genealogy.Contracts;

namespace MES.SyncApi.Services.Genealogy;

public sealed class GenealogyQueryService(IGenealogyOracleRepository repository) : IGenealogyQueryService
{
    public const string ContextName = GenealogyServiceContexts.Query;

    private const string ResolveLotFromCurrentSql = """
        SELECT LOT_ID, OPER, LOT_CMF_4
        FROM MWIPLOTSTS
        WHERE LOT_ID = :lotId
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string ResolveLotFromHistorySql = """
        SELECT LOT_ID, OPER
        FROM (
            SELECT LOT_ID, OPER, TRAN_TIME, HIST_SEQ
            FROM MWIPLOTHIS
            WHERE LOT_ID = :lotId
            ORDER BY TRAN_TIME DESC, HIST_SEQ DESC
        )
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string ResolveWaferFromCurrentSql = """
        SELECT LOT_ID
        FROM (
            SELECT LOT_ID, LAST_TRAN_TIME
            FROM CWIPLOTWAF
            WHERE WAFER_ID = :waferId
            ORDER BY LAST_TRAN_TIME DESC
        )
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string ResolveWaferFromHistorySql = """
        SELECT LOT_ID
        FROM (
            SELECT LOT_ID, TRAN_TIME, HIST_SEQ
            FROM CWIPLOTWFH
            WHERE WAFER_ID = :waferId
            ORDER BY TRAN_TIME DESC, HIST_SEQ DESC
        )
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string ResolveBoxSql = """
        SELECT LOT_ID
        FROM (
            SELECT LOT_ID, TRAN_TIME
            FROM CWIPLOTPAK
            WHERE LPN_BOX = :boxId
            ORDER BY TRAN_TIME DESC
        )
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string ResolveCustomerSql = """
        SELECT LOT_ID, OPER, LOT_CMF_4
        FROM MWIPLOTSTS
        WHERE LOT_ID = :lotId
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string GetCurrentLotSnapshotSql = """
        SELECT
            LOT_ID,
            MAT_ID,
            LOT_TYPE,
            FLOW,
            OPER,
            QTY_1,
            QTY_2,
            QTY_3,
            START_QTY_2,
            LOT_CMF_4
        FROM MWIPLOTSTS
        WHERE LOT_ID = :lotId
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string GetLotHistorySnapshotSql = """
        SELECT
            LOT_ID,
            OPER,
            QTY_1,
            QTY_2,
            QTY_3
        FROM (
            SELECT
                LOT_ID,
                OPER,
                QTY_1,
                QTY_2,
                QTY_3,
                TRAN_TIME,
                HIST_SEQ
            FROM MWIPLOTHIS
            WHERE LOT_ID = :lotId
              AND (:operId IS NULL OR OPER = :operId)
            ORDER BY TRAN_TIME DESC, HIST_SEQ DESC
        )
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string SplitCandidatesSql = """
        SELECT LOT_ID, OPER, FROM_TO_FLAG, FROM_TO_LOT_ID, TRAN_TIME, HIST_SEQ
        FROM MWIPLOTSPL
        WHERE LOT_ID = :lotId
           OR FROM_TO_LOT_ID = :lotId
        """;

    private const string CombineCandidatesSql = """
        SELECT LOT_ID, OPER, FROM_TO_FLAG, FROM_TO_LOT_ID, TRAN_TIME, HIST_SEQ
        FROM MWIPLOTCMB
        WHERE LOT_ID = :lotId
           OR FROM_TO_LOT_ID = :lotId
        """;

    private const string PnpCandidatesSql = """
        SELECT SB_P_LOTID, SB_WAFER_LOTID
        FROM SB_WIP_LOT_PNP
        WHERE SB_P_LOTID = :lotId
           OR SB_WAFER_LOTID = :lotId
        """;

    private const string WaferCurrentCandidatesSql = """
        SELECT
            LOT_ID,
            FROM_TO_WAFER_1_LOT, FROM_TO_WAFER_2_LOT, FROM_TO_WAFER_3_LOT, FROM_TO_WAFER_4_LOT, FROM_TO_WAFER_5_LOT,
            FROM_TO_WAFER_6_LOT, FROM_TO_WAFER_7_LOT, FROM_TO_WAFER_8_LOT, FROM_TO_WAFER_9_LOT, FROM_TO_WAFER_10_LOT,
            FROM_TO_WAFER_11_LOT, FROM_TO_WAFER_12_LOT, FROM_TO_WAFER_13_LOT, FROM_TO_WAFER_14_LOT, FROM_TO_WAFER_15_LOT,
            FROM_TO_WAFER_16_LOT, FROM_TO_WAFER_17_LOT, FROM_TO_WAFER_18_LOT, FROM_TO_WAFER_19_LOT, FROM_TO_WAFER_20_LOT
        FROM CWIPLOTWAF
        WHERE LOT_ID = :lotId
        """;

    private const string WaferHistoryCandidatesSql = """
        SELECT
            LOT_ID,
            HIST_SEQ,
            TRAN_TIME,
            FROM_TO_WAFER_1_LOT, FROM_TO_WAFER_2_LOT, FROM_TO_WAFER_3_LOT, FROM_TO_WAFER_4_LOT, FROM_TO_WAFER_5_LOT,
            FROM_TO_WAFER_6_LOT, FROM_TO_WAFER_7_LOT, FROM_TO_WAFER_8_LOT, FROM_TO_WAFER_9_LOT, FROM_TO_WAFER_10_LOT,
            FROM_TO_WAFER_11_LOT, FROM_TO_WAFER_12_LOT, FROM_TO_WAFER_13_LOT, FROM_TO_WAFER_14_LOT, FROM_TO_WAFER_15_LOT,
            FROM_TO_WAFER_16_LOT, FROM_TO_WAFER_17_LOT, FROM_TO_WAFER_18_LOT, FROM_TO_WAFER_19_LOT, FROM_TO_WAFER_20_LOT
        FROM CWIPLOTWFH
        WHERE LOT_ID = :lotId
        ORDER BY TRAN_TIME DESC, HIST_SEQ DESC
        """;

    private const string HistoryCandidatesSql = """
        SELECT
            LOT_ID,
            OPER,
            FROM_TO_FLAG,
            FROM_TO_LOT_ID,
            FROM_TO_OPER,
            TRAN_CODE,
            TRAN_TIME,
            HIST_SEQ
        FROM MWIPLOTHIS
        WHERE (LOT_ID = :lotId OR FROM_TO_LOT_ID = :lotId)
          AND TRAN_CODE IN ('SPLIT', 'Split', 'COMBINE', 'MERGE', 'REWORK')
        ORDER BY TRAN_TIME DESC, HIST_SEQ DESC
        """;

    private const string OperationNameSql = """
        SELECT OPER_DESC
        FROM MWIPOPRDEF
        WHERE OPER = :operId
        FETCH FIRST 1 ROWS ONLY
        """;

    private const string LossQtySql = """
        SELECT SUM(TOTAL_LOSS_QTY) AS LOSS_QTY
        FROM MWIPLOTLOS
        WHERE LOT_ID = :lotId
          AND (:operId IS NULL OR OPER = :operId)
        """;

    private const string PanelIdsCurrentSql = """
        SELECT DISTINCT WAFER_ID
        FROM CWIPLOTWAF
        WHERE LOT_ID = :lotId
          AND WAFER_ID IS NOT NULL
        ORDER BY WAFER_ID
        """;

    private const string PanelIdsHistorySql = """
        SELECT DISTINCT WAFER_ID
        FROM CWIPLOTWFH
        WHERE LOT_ID = :lotId
          AND WAFER_ID IS NOT NULL
        ORDER BY WAFER_ID
        """;

    private const string ReelIdsSql = """
        SELECT DISTINCT REEL_ID
        FROM CWIPRLLHIS
        WHERE LOT_ID = :lotId
          AND REEL_ID IS NOT NULL
        ORDER BY REEL_ID
        """;

    private const string BoxIdsSql = """
        SELECT DISTINCT LPN_BOX
        FROM CWIPLOTPAK
        WHERE LOT_ID = :lotId
          AND LPN_BOX IS NOT NULL
        ORDER BY LPN_BOX
        """;

    private const string TimelineSql = """
        SELECT HIST_SEQ, TRAN_TIME, TRAN_CODE, OPER, TRAN_COMMENT, OLD_QTY_2, QTY_2
        FROM MWIPLOTHIS
        WHERE LOT_ID = :lotId
        ORDER BY TRAN_TIME DESC, HIST_SEQ DESC
        """;

    public async Task<GenealogyResolvedLotContext?> ResolveLotIdAsync(string lotId, CancellationToken cancellationToken)
    {
        var trimmedLotId = lotId.Trim();
        var current = await repository.QueryAsync(ResolveLotFromCurrentSql, [("lotId", trimmedLotId)], MapLotResolutionRow, cancellationToken);
        if (current.Count > 0)
        {
            return current[0];
        }

        var history = await repository.QueryAsync(ResolveLotFromHistorySql, [("lotId", trimmedLotId)], MapLotResolutionRow, cancellationToken);
        if (history.Count == 0)
        {
            return null;
        }

        return new GenealogyResolvedLotContext
        {
            ResolvedLotId = history[0].ResolvedLotId,
            ResolvedOperId = history[0].ResolvedOperId,
            ResolvedCustomerId = await GetCustomerIdByLotIdAsync(history[0].ResolvedLotId, cancellationToken)
        };
    }

    public async Task<GenealogyResolvedLotContext?> ResolveWaferIdAsync(string waferId, CancellationToken cancellationToken)
    {
        var trimmedWaferId = waferId.Trim();
        var current = await repository.QueryAsync(ResolveWaferFromCurrentSql, [("waferId", trimmedWaferId)], MapLotIdOnlyRow, cancellationToken);
        if (current.Count > 0)
        {
            return await BuildContextFromLotIdAsync(current[0], cancellationToken);
        }

        var history = await repository.QueryAsync(ResolveWaferFromHistorySql, [("waferId", trimmedWaferId)], MapLotIdOnlyRow, cancellationToken);
        return history.Count == 0 ? null : await BuildContextFromLotIdAsync(history[0], cancellationToken);
    }

    public async Task<GenealogyResolvedLotContext?> ResolveBoxIdAsync(string boxId, CancellationToken cancellationToken)
    {
        var trimmedBoxId = boxId.Trim();
        var rows = await repository.QueryAsync(ResolveBoxSql, [("boxId", trimmedBoxId)], MapLotIdOnlyRow, cancellationToken);
        return rows.Count == 0 ? null : await BuildContextFromLotIdAsync(rows[0], cancellationToken);
    }

    public async Task<string?> GetCustomerIdByLotIdAsync(string lotId, CancellationToken cancellationToken)
    {
        var rows = await repository.QueryAsync(ResolveCustomerSql, [("lotId", lotId.Trim())], MapLotResolutionRow, cancellationToken);
        return rows.Count > 0 ? NullIfWhitespace(rows[0].ResolvedCustomerId) : null;
    }

    public async Task<GenealogyLotSnapshot?> GetLotSnapshotAsync(string lotId, string? operId, CancellationToken cancellationToken)
    {
        var normalizedLotId = lotId.Trim();
        var normalizedOperId = string.IsNullOrWhiteSpace(operId) ? null : operId.Trim();

        var current = await repository.QueryAsync(
            GetCurrentLotSnapshotSql,
            [("lotId", normalizedLotId)],
            MapCurrentLotSnapshotRow,
            cancellationToken);

        var currentSnapshot = current.Count > 0 ? current[0] : null;
        if (currentSnapshot is not null &&
            (string.IsNullOrWhiteSpace(normalizedOperId) || EqualsIgnoreCase(currentSnapshot.OperId, normalizedOperId)))
        {
            return currentSnapshot;
        }

        var history = await repository.QueryAsync(
            GetLotHistorySnapshotSql,
            [("lotId", normalizedLotId), ("operId", normalizedOperId ?? (object)DBNull.Value)],
            MapHistoryLotSnapshotRow,
            cancellationToken);

        if (history.Count > 0)
        {
            return MergeHistorySnapshot(currentSnapshot, history[0], normalizedOperId);
        }

        if (currentSnapshot is not null && !string.IsNullOrWhiteSpace(normalizedOperId))
        {
            return new GenealogyLotSnapshot
            {
                LotId = currentSnapshot.LotId,
                Product = currentSnapshot.Product,
                LotType = currentSnapshot.LotType,
                Stage = currentSnapshot.Stage,
                OperId = normalizedOperId,
                Qty1 = currentSnapshot.Qty1,
                Qty2 = currentSnapshot.Qty2,
                Qty3 = currentSnapshot.Qty3,
                StartQty2 = currentSnapshot.StartQty2,
                CustomerId = currentSnapshot.CustomerId,
                IsCurrentSnapshot = false
            };
        }

        return currentSnapshot;
    }

    public async Task<IReadOnlyList<GenealogyParentCandidate>> GetParentCandidatesAsync(GenealogyLotSnapshot snapshot, CancellationToken cancellationToken)
    {
        var lotId = snapshot.LotId.Trim();
        var candidates = new List<GenealogyParentCandidate>();

        var splitRows = await repository.QueryAsync(SplitCandidatesSql, [("lotId", lotId)], MapLinkRow, cancellationToken);
        candidates.AddRange(MapDirectionalSplitCandidates(splitRows, lotId, "MWIPLOTSPL"));

        var combineRows = await repository.QueryAsync(CombineCandidatesSql, [("lotId", lotId)], MapLinkRow, cancellationToken);
        candidates.AddRange(MapDirectionalCombineCandidates(combineRows, lotId, "MWIPLOTCMB"));

        var pnpRows = await repository.QueryAsync(PnpCandidatesSql, [("lotId", lotId)], MapPnpRow, cancellationToken);
        foreach (var row in pnpRows)
        {
            if (EqualsIgnoreCase(row.PanelLotId, lotId) && !string.IsNullOrWhiteSpace(row.AssemblyLotId))
            {
                candidates.Add(new GenealogyParentCandidate
                {
                    ParentLotId = row.AssemblyLotId!,
                    ParentOperId = "11010",
                    ChildLotId = lotId,
                    ChildOperId = snapshot.OperId,
                    RelationshipSource = GenealogyRelationshipSource.Direct,
                    EventType = GenealogyEventType.PnpLink,
                    Evidence = "SB_WIP_LOT_PNP"
                });
            }
        }

        var waferCurrentRows = await repository.QueryAsync(WaferCurrentCandidatesSql, [("lotId", lotId)], MapWaferLinkRow, cancellationToken);
        candidates.AddRange(MapWaferCandidates(waferCurrentRows, lotId, snapshot.OperId, GenealogyRelationshipSource.Inferred, "CWIPLOTWAF"));

        var waferHistoryRows = await repository.QueryAsync(WaferHistoryCandidatesSql, [("lotId", lotId)], MapWaferHistoryLinkRow, cancellationToken);
        candidates.AddRange(MapWaferHistoryCandidates(waferHistoryRows, lotId, snapshot.OperId, "CWIPLOTWFH"));

        var historyRows = await repository.QueryAsync(HistoryCandidatesSql, [("lotId", lotId)], MapHistoryLinkRow, cancellationToken);
        candidates.AddRange(MapHistoryCandidates(historyRows, lotId));

        return candidates
            .Where(c => !string.IsNullOrWhiteSpace(c.ParentLotId))
            .Where(c => !EqualsIgnoreCase(c.ParentLotId, lotId) || !string.IsNullOrWhiteSpace(c.ParentOperId))
            .GroupBy(c => $"{c.ParentLotId}|{c.ParentOperId}|{c.ChildLotId}|{c.ChildOperId}|{c.RelationshipSource}|{c.EventType}")
            .Select(g => g.OrderBy(c => c.RelationshipSource).ThenByDescending(c => c.TranTime).ThenByDescending(c => c.HistSeq).First())
            .OrderBy(c => c.RelationshipSource)
            .ThenByDescending(c => c.TranTime)
            .ThenByDescending(c => c.HistSeq)
            .ToList();
    }

    public async Task<string?> GetOperationNameAsync(string operId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(operId))
        {
            return null;
        }

        var rows = await repository.QueryAsync(
            OperationNameSql,
            [("operId", operId.Trim())],
            reader => GetNullableString(reader, "OPER_DESC"),
            cancellationToken);

        return rows.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }

    public async Task<decimal?> GetLossQtyAsync(string lotId, string? operId, CancellationToken cancellationToken)
    {
        var rows = await repository.QueryAsync(
            LossQtySql,
            [("lotId", lotId.Trim()), ("operId", string.IsNullOrWhiteSpace(operId) ? DBNull.Value : operId!.Trim())],
            reader => GetNullableDecimal(reader, "LOSS_QTY"),
            cancellationToken);

        return rows.FirstOrDefault();
    }

    public async Task<IReadOnlyList<string>> GetPanelOrSubPanelIdsAsync(string lotId, CancellationToken cancellationToken)
    {
        var current = await repository.QueryAsync(
            PanelIdsCurrentSql,
            [("lotId", lotId.Trim())],
            reader => GetString(reader, "WAFER_ID"),
            cancellationToken);

        if (current.Count > 0)
        {
            return current.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        var history = await repository.QueryAsync(
            PanelIdsHistorySql,
            [("lotId", lotId.Trim())],
            reader => GetString(reader, "WAFER_ID"),
            cancellationToken);

        return history.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<string>> GetReelIdsAsync(string lotId, CancellationToken cancellationToken)
    {
        var rows = await repository.QueryAsync(
            ReelIdsSql,
            [("lotId", lotId.Trim())],
            reader => GetString(reader, "REEL_ID"),
            cancellationToken);

        return rows.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<string>> GetBoxIdsAsync(string lotId, CancellationToken cancellationToken)
    {
        var rows = await repository.QueryAsync(
            BoxIdsSql,
            [("lotId", lotId.Trim())],
            reader => GetString(reader, "LPN_BOX"),
            cancellationToken);

        return rows.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyList<LotGenealogyTimelineEntryDto>> GetTimelineEntriesAsync(string lotId, string? operId, CancellationToken cancellationToken)
    {
        var rows = await repository.QueryAsync(
            TimelineSql,
            [("lotId", lotId.Trim())],
            MapTimelineEntry,
            cancellationToken);

        var normalizedOperId = string.IsNullOrWhiteSpace(operId) ? null : operId.Trim();

        return rows
            .Where(entry => ShouldIncludeTimelineEntry(entry, normalizedOperId))
            .ToList();
    }

    private async Task<GenealogyResolvedLotContext> BuildContextFromLotIdAsync(string lotId, CancellationToken cancellationToken)
    {
        var current = await repository.QueryAsync(ResolveLotFromCurrentSql, [("lotId", lotId)], MapLotResolutionRow, cancellationToken);
        if (current.Count > 0)
        {
            return current[0];
        }

        var history = await repository.QueryAsync(ResolveLotFromHistorySql, [("lotId", lotId)], MapLotResolutionRow, cancellationToken);
        if (history.Count == 0)
        {
            return new GenealogyResolvedLotContext { ResolvedLotId = lotId };
        }

        return new GenealogyResolvedLotContext
        {
            ResolvedLotId = history[0].ResolvedLotId,
            ResolvedOperId = history[0].ResolvedOperId,
            ResolvedCustomerId = await GetCustomerIdByLotIdAsync(history[0].ResolvedLotId, cancellationToken)
        };
    }

    private static GenealogyResolvedLotContext MapLotResolutionRow(IDataReader reader) => new()
    {
        ResolvedLotId = GetString(reader, "LOT_ID"),
        ResolvedOperId = GetNullableString(reader, "OPER"),
        ResolvedCustomerId = GetNullableString(reader, "LOT_CMF_4")
    };

    private static string MapLotIdOnlyRow(IDataReader reader) => GetString(reader, "LOT_ID");

    private static GenealogyLotSnapshot MapCurrentLotSnapshotRow(IDataReader reader) => new()
    {
        LotId = GetString(reader, "LOT_ID"),
        Product = GetNullableString(reader, "MAT_ID"),
        LotType = GetNullableString(reader, "LOT_TYPE"),
        Stage = GetNullableString(reader, "FLOW"),
        OperId = GetNullableString(reader, "OPER"),
        Qty1 = GetNullableDecimal(reader, "QTY_1"),
        Qty2 = GetNullableDecimal(reader, "QTY_2"),
        Qty3 = GetNullableDecimal(reader, "QTY_3"),
        StartQty2 = GetNullableDecimal(reader, "START_QTY_2"),
        CustomerId = GetNullableString(reader, "LOT_CMF_4"),
        IsCurrentSnapshot = true
    };

    private static GenealogyLotSnapshot MapHistoryLotSnapshotRow(IDataReader reader) => new()
    {
        LotId = GetString(reader, "LOT_ID"),
        OperId = GetNullableString(reader, "OPER"),
        Qty1 = GetNullableDecimal(reader, "QTY_1"),
        Qty2 = GetNullableDecimal(reader, "QTY_2"),
        Qty3 = GetNullableDecimal(reader, "QTY_3"),
        IsCurrentSnapshot = false
    };

    private static GenealogyLotSnapshot MergeHistorySnapshot(
        GenealogyLotSnapshot? currentSnapshot,
        GenealogyLotSnapshot historySnapshot,
        string? requestedOperId)
    {
        if (currentSnapshot is null)
        {
            return requestedOperId is null
                ? historySnapshot
                : new GenealogyLotSnapshot
                {
                    LotId = historySnapshot.LotId,
                    Product = historySnapshot.Product,
                    LotType = historySnapshot.LotType,
                    Stage = historySnapshot.Stage,
                    OperId = requestedOperId,
                    Qty1 = historySnapshot.Qty1,
                    Qty2 = historySnapshot.Qty2,
                    Qty3 = historySnapshot.Qty3,
                    StartQty2 = historySnapshot.StartQty2,
                    CustomerId = historySnapshot.CustomerId,
                    IsCurrentSnapshot = false
                };
        }

        return new GenealogyLotSnapshot
        {
            LotId = currentSnapshot.LotId,
            Product = currentSnapshot.Product,
            LotType = currentSnapshot.LotType,
            Stage = currentSnapshot.Stage,
            OperId = requestedOperId ?? historySnapshot.OperId ?? currentSnapshot.OperId,
            Qty1 = historySnapshot.Qty1 ?? currentSnapshot.Qty1,
            Qty2 = historySnapshot.Qty2 ?? currentSnapshot.Qty2,
            Qty3 = historySnapshot.Qty3 ?? currentSnapshot.Qty3,
            StartQty2 = currentSnapshot.StartQty2,
            CustomerId = currentSnapshot.CustomerId,
            IsCurrentSnapshot = false
        };
    }

    private static GenealogyLinkRow MapLinkRow(IDataReader reader) => new()
    {
        LotId = GetString(reader, "LOT_ID"),
        OperId = GetNullableString(reader, "OPER"),
        FromToFlag = GetNullableString(reader, "FROM_TO_FLAG"),
        FromToLotId = GetNullableString(reader, "FROM_TO_LOT_ID"),
        TranTime = GetNullableDateTimeOffset(reader, "TRAN_TIME"),
        HistSeq = GetNullableLong(reader, "HIST_SEQ")
    };

    private static GenealogyPnpRow MapPnpRow(IDataReader reader) => new()
    {
        PanelLotId = GetNullableString(reader, "SB_P_LOTID"),
        AssemblyLotId = GetNullableString(reader, "SB_WAFER_LOTID")
    };

    private static GenealogyWaferLinkRow MapWaferLinkRow(IDataReader reader)
    {
        var linkedLots = new List<string>();
        for (var index = 1; index <= 20; index++)
        {
            var value = GetNullableString(reader, $"FROM_TO_WAFER_{index}_LOT");
            if (!string.IsNullOrWhiteSpace(value))
            {
                linkedLots.Add(value);
            }
        }

        return new GenealogyWaferLinkRow { LotId = GetString(reader, "LOT_ID"), LinkedLots = linkedLots };
    }

    private static GenealogyWaferHistoryLinkRow MapWaferHistoryLinkRow(IDataReader reader)
    {
        var row = new GenealogyWaferHistoryLinkRow
        {
            LotId = GetString(reader, "LOT_ID"),
            HistSeq = GetNullableLong(reader, "HIST_SEQ"),
            TranTime = GetNullableDateTimeOffset(reader, "TRAN_TIME")
        };

        for (var index = 1; index <= 20; index++)
        {
            var value = GetNullableString(reader, $"FROM_TO_WAFER_{index}_LOT");
            if (!string.IsNullOrWhiteSpace(value))
            {
                row.LinkedLots.Add(value);
            }
        }

        return row;
    }

    private static GenealogyHistoryLinkRow MapHistoryLinkRow(IDataReader reader) => new()
    {
        LotId = GetString(reader, "LOT_ID"),
        OperId = GetNullableString(reader, "OPER"),
        FromToFlag = GetNullableString(reader, "FROM_TO_FLAG"),
        FromToLotId = GetNullableString(reader, "FROM_TO_LOT_ID"),
        FromToOperId = GetNullableString(reader, "FROM_TO_OPER"),
        TranCode = GetNullableString(reader, "TRAN_CODE"),
        TranTime = GetNullableDateTimeOffset(reader, "TRAN_TIME"),
        HistSeq = GetNullableLong(reader, "HIST_SEQ")
    };

    private static IEnumerable<GenealogyParentCandidate> MapDirectionalSplitCandidates(IEnumerable<GenealogyLinkRow> rows, string currentLotId, string evidence)
    {
        foreach (var row in rows)
        {
            if (EqualsIgnoreCase(row.LotId, currentLotId) &&
                EqualsIgnoreCase(row.FromToFlag, "T") &&
                !string.IsNullOrWhiteSpace(row.FromToLotId))
            {
                yield return new GenealogyParentCandidate
                {
                    ParentLotId = row.FromToLotId!,
                    ParentOperId = row.OperId,
                    ChildLotId = currentLotId,
                    ChildOperId = row.OperId,
                    RelationshipSource = GenealogyRelationshipSource.Direct,
                    EventType = GenealogyEventType.Split,
                    TranTime = row.TranTime,
                    HistSeq = row.HistSeq,
                    Evidence = evidence
                };
            }

            if (EqualsIgnoreCase(row.FromToLotId, currentLotId) &&
                EqualsIgnoreCase(row.FromToFlag, "F") &&
                !string.IsNullOrWhiteSpace(row.LotId))
            {
                yield return new GenealogyParentCandidate
                {
                    ParentLotId = row.LotId,
                    ParentOperId = row.OperId,
                    ChildLotId = currentLotId,
                    ChildOperId = row.OperId,
                    RelationshipSource = GenealogyRelationshipSource.Direct,
                    EventType = GenealogyEventType.Split,
                    TranTime = row.TranTime,
                    HistSeq = row.HistSeq,
                    Evidence = evidence
                };
            }
        }
    }

    private static IEnumerable<GenealogyParentCandidate> MapDirectionalCombineCandidates(IEnumerable<GenealogyLinkRow> rows, string currentLotId, string evidence)
    {
        foreach (var row in rows)
        {
            if (EqualsIgnoreCase(row.LotId, currentLotId) &&
                EqualsIgnoreCase(row.FromToFlag, "T") &&
                !string.IsNullOrWhiteSpace(row.FromToLotId))
            {
                yield return new GenealogyParentCandidate
                {
                    ParentLotId = row.FromToLotId!,
                    ParentOperId = row.OperId,
                    ChildLotId = currentLotId,
                    ChildOperId = row.OperId,
                    RelationshipSource = GenealogyRelationshipSource.Direct,
                    EventType = GenealogyEventType.Combine,
                    TranTime = row.TranTime,
                    HistSeq = row.HistSeq,
                    Evidence = evidence
                };
            }

            if (EqualsIgnoreCase(row.FromToLotId, currentLotId) &&
                EqualsIgnoreCase(row.FromToFlag, "F") &&
                !string.IsNullOrWhiteSpace(row.LotId))
            {
                yield return new GenealogyParentCandidate
                {
                    ParentLotId = row.LotId,
                    ParentOperId = row.OperId,
                    ChildLotId = currentLotId,
                    ChildOperId = row.OperId,
                    RelationshipSource = GenealogyRelationshipSource.Direct,
                    EventType = GenealogyEventType.Combine,
                    TranTime = row.TranTime,
                    HistSeq = row.HistSeq,
                    Evidence = evidence
                };
            }
        }
    }

    private static IEnumerable<GenealogyParentCandidate> MapWaferCandidates(IEnumerable<GenealogyWaferLinkRow> rows, string currentLotId, string? currentOperId, GenealogyRelationshipSource source, string evidence)
    {
        foreach (var row in rows)
        {
            foreach (var linkedLot in row.LinkedLots.Where(linkedLot => !EqualsIgnoreCase(linkedLot, currentLotId)))
            {
                yield return new GenealogyParentCandidate
                {
                    ParentLotId = linkedLot,
                    ChildLotId = currentLotId,
                    ChildOperId = currentOperId,
                    RelationshipSource = source,
                    EventType = GenealogyEventType.Inferred,
                    IsInferred = true,
                    Evidence = evidence
                };
            }
        }
    }

    private static IEnumerable<GenealogyParentCandidate> MapWaferHistoryCandidates(IEnumerable<GenealogyWaferHistoryLinkRow> rows, string currentLotId, string? currentOperId, string evidence)
    {
        foreach (var row in rows)
        {
            foreach (var linkedLot in row.LinkedLots.Where(linkedLot => !EqualsIgnoreCase(linkedLot, currentLotId)))
            {
                yield return new GenealogyParentCandidate
                {
                    ParentLotId = linkedLot,
                    ChildLotId = currentLotId,
                    ChildOperId = currentOperId,
                    RelationshipSource = GenealogyRelationshipSource.Inferred,
                    EventType = GenealogyEventType.Inferred,
                    IsInferred = true,
                    TranTime = row.TranTime,
                    HistSeq = row.HistSeq,
                    Evidence = evidence
                };
            }
        }
    }

    private static IEnumerable<GenealogyParentCandidate> MapHistoryCandidates(IEnumerable<GenealogyHistoryLinkRow> rows, string currentLotId)
    {
        foreach (var row in rows)
        {
            var eventType = MapHistoryTranCodeToEventType(row.TranCode);
            if (eventType == GenealogyEventType.Unknown)
            {
                continue;
            }

            if (!TryMapHistoryParent(row, currentLotId, eventType, out var parentLotId, out var parentOperId))
            {
                continue;
            }

            yield return new GenealogyParentCandidate
            {
                ParentLotId = parentLotId,
                ParentOperId = parentOperId,
                ChildLotId = currentLotId,
                ChildOperId = row.OperId,
                RelationshipSource = GenealogyRelationshipSource.History,
                EventType = eventType,
                IsRework = eventType == GenealogyEventType.Rework,
                TranTime = row.TranTime,
                HistSeq = row.HistSeq,
                Evidence = "MWIPLOTHIS"
            };
        }
    }

    private static bool TryMapHistoryParent(
        GenealogyHistoryLinkRow row,
        string currentLotId,
        GenealogyEventType eventType,
        out string parentLotId,
        out string? parentOperId)
    {
        parentLotId = string.Empty;
        parentOperId = null;

        var flag = row.FromToFlag?.Trim().ToUpperInvariant();

        switch (eventType)
        {
            case GenealogyEventType.Split:
                if (EqualsIgnoreCase(row.LotId, currentLotId) && flag == "T" && !string.IsNullOrWhiteSpace(row.FromToLotId))
                {
                    parentLotId = row.FromToLotId!;
                    parentOperId = row.FromToOperId ?? row.OperId;
                    return true;
                }

                if (EqualsIgnoreCase(row.FromToLotId, currentLotId) && flag == "F" && !string.IsNullOrWhiteSpace(row.LotId))
                {
                    parentLotId = row.LotId;
                    parentOperId = row.OperId;
                    return true;
                }

                return false;

            case GenealogyEventType.Combine:
            case GenealogyEventType.Merge:
                if (EqualsIgnoreCase(row.LotId, currentLotId) && flag == "T" && !string.IsNullOrWhiteSpace(row.FromToLotId))
                {
                    parentLotId = row.FromToLotId!;
                    parentOperId = row.FromToOperId ?? row.OperId;
                    return true;
                }

                if (EqualsIgnoreCase(row.FromToLotId, currentLotId) && flag == "F" && !string.IsNullOrWhiteSpace(row.LotId))
                {
                    parentLotId = row.LotId;
                    parentOperId = row.OperId;
                    return true;
                }

                return false;

            case GenealogyEventType.Rework:
            case GenealogyEventType.Adapt:
            case GenealogyEventType.Link:
                if (EqualsIgnoreCase(row.LotId, currentLotId) && !string.IsNullOrWhiteSpace(row.FromToLotId))
                {
                    parentLotId = row.FromToLotId!;
                    parentOperId = row.FromToOperId ?? row.OperId;
                    return true;
                }

                return false;

            default:
                return false;
        }
    }

    private static GenealogyEventType MapHistoryTranCodeToEventType(string? tranCode) => tranCode?.Trim().ToUpperInvariant() switch
    {
        "SPLIT" => GenealogyEventType.Split,
        "COMBINE" => GenealogyEventType.Combine,
        "MERGE" => GenealogyEventType.Merge,
        "REWORK" => GenealogyEventType.Rework,
        _ => GenealogyEventType.Unknown
    };

    private static GenealogyEventType MapTimelineTranCodeToEventType(string? tranCode, decimal? oldQty2, decimal? qty2)
    {
        return tranCode?.Trim().ToUpperInvariant() switch
        {
            "SPLIT" => GenealogyEventType.Split,
            "COMBINE" => GenealogyEventType.Combine,
            "MERGE" => GenealogyEventType.Merge,
            "REWORK" => GenealogyEventType.Rework,
            "LOSS" => GenealogyEventType.Loss,
            "ADAPT" when oldQty2.HasValue && qty2.HasValue && oldQty2.Value > 0 && oldQty2.Value != qty2.Value => GenealogyEventType.Adapt,
            "MOVE" => GenealogyEventType.Link,
            _ => GenealogyEventType.Unknown
        };
    }

    private static LotGenealogyTimelineEntryDto MapTimelineEntry(IDataReader reader)
    {
        var tranCode = GetNullableString(reader, "TRAN_CODE");
        var oldQty2 = GetNullableDecimal(reader, "OLD_QTY_2");
        var qty2 = GetNullableDecimal(reader, "QTY_2");

        return new LotGenealogyTimelineEntryDto
        {
            HistSeq = GetNullableLong(reader, "HIST_SEQ"),
            TranTime = GetNullableDateTimeOffset(reader, "TRAN_TIME"),
            TranCode = tranCode ?? string.Empty,
            OperId = GetNullableString(reader, "OPER") ?? string.Empty,
            OperName = string.Empty,
            Comment = GetNullableString(reader, "TRAN_COMMENT") ?? string.Empty,
            OldQty2 = oldQty2,
            Qty2 = qty2,
            EventType = MapTimelineTranCodeToEventType(tranCode, oldQty2, qty2)
        };
    }

    private static bool ShouldIncludeTimelineEntry(LotGenealogyTimelineEntryDto entry, string? operId)
    {
        if (!string.IsNullOrWhiteSpace(operId) && !EqualsIgnoreCase(entry.OperId, operId))
        {
            return false;
        }

        if (entry.TranCode.Equals("ADAPT", StringComparison.OrdinalIgnoreCase))
        {
            return entry.EventType == GenealogyEventType.Adapt;
        }

        return true;
    }

    private static string GetString(IDataRecord record, string columnName)
    {
        var ordinal = record.GetOrdinal(columnName);
        return record.IsDBNull(ordinal) ? string.Empty : Convert.ToString(record.GetValue(ordinal)) ?? string.Empty;
    }

    private static string? GetNullableString(IDataRecord record, string columnName)
    {
        var ordinal = record.GetOrdinal(columnName);
        return record.IsDBNull(ordinal) ? null : NullIfWhitespace(Convert.ToString(record.GetValue(ordinal)));
    }

    private static decimal? GetNullableDecimal(IDataRecord record, string columnName)
    {
        var ordinal = record.GetOrdinal(columnName);
        return record.IsDBNull(ordinal) ? null : Convert.ToDecimal(record.GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    private static long? GetNullableLong(IDataRecord record, string columnName)
    {
        var ordinal = record.GetOrdinal(columnName);
        return record.IsDBNull(ordinal) ? null : Convert.ToInt64(record.GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset? GetNullableDateTimeOffset(IDataRecord record, string columnName)
    {
        var value = GetNullableString(record, columnName);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTimeOffset.TryParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed))
        {
            return parsed;
        }

        return DateTimeOffset.TryParse(value, out parsed) ? parsed : null;
    }

    private static bool EqualsIgnoreCase(string? left, string? right)
    {
        return string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static string? NullIfWhitespace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed class GenealogyLinkRow
    {
        public string LotId { get; init; } = string.Empty;
        public string? OperId { get; init; }
        public string? FromToFlag { get; init; }
        public string? FromToLotId { get; init; }
        public DateTimeOffset? TranTime { get; init; }
        public long? HistSeq { get; init; }
    }

    private sealed class GenealogyPnpRow
    {
        public string? PanelLotId { get; init; }
        public string? AssemblyLotId { get; init; }
    }

    private sealed class GenealogyWaferLinkRow
    {
        public string LotId { get; init; } = string.Empty;
        public List<string> LinkedLots { get; init; } = new();
    }

    private sealed class GenealogyWaferHistoryLinkRow
    {
        public string LotId { get; init; } = string.Empty;
        public long? HistSeq { get; init; }
        public DateTimeOffset? TranTime { get; init; }
        public List<string> LinkedLots { get; init; } = new();
    }

    private sealed class GenealogyHistoryLinkRow
    {
        public string LotId { get; init; } = string.Empty;
        public string? OperId { get; init; }
        public string? FromToFlag { get; init; }
        public string? FromToLotId { get; init; }
        public string? FromToOperId { get; init; }
        public string? TranCode { get; init; }
        public DateTimeOffset? TranTime { get; init; }
        public long? HistSeq { get; init; }
    }
}
