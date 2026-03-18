using MES.Dashboard.Application.Sync.Contracts;

namespace MauiApp1.Components.TaskBoard;

public sealed record BoardPreset(string Key, string Label, string Description);
public sealed record BoardSummaryCard(string Label, string Value, string Description);
public sealed record ConflictDetails(string OperationLabel, IReadOnlyList<ConflictFieldRow> Rows, IReadOnlyList<string> ConflictFields, string? ServerRowVersion);
public sealed record ConflictFieldRow(string Label, string LocalValue, string ServerValue, bool IsConflicted, bool IsDifferent = true);

public sealed record TaskBoardConflictViewModel(
    ConflictInboxEntry Conflict,
    ConflictDetails Details,
    string Summary,
    bool IsExpanded);
