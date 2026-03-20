using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MauiApp1;
using MauiApp1.Components.TaskBoard;
using MauiApp1.Models;
using MauiApp1.Services;
using MES.Dashboard.Application.Sync.Contracts;
using System.Globalization;
using System.Text.Json;

namespace MauiApp1.Components.Pages
{
    public partial class TaskBoard : IAsyncDisposable
    {
        [Inject]
        public required TaskService TaskService { get; set; }
        [Inject]
        public required ISyncOrchestrator SyncOrchestrator { get; set; }
        [Inject]
        public required IConflictInboxService ConflictInboxService { get; set; }

        private readonly List<KanbanColumn> Columns = new()
        {
            new("backlog",    "Backlog",     "#8b95a5"),
            new("inprogress", "In Progress", "#3b82f6"),
            new("waiting",    "Waiting",     "#f59e0b"),
            new("done",       "Done",        "#22c55e"),
        };

        private bool _notesPasteBound;
        private readonly List<TaskItem> Tasks = new();
        private IReadOnlyList<TaskActivityLog> taskActivity = Array.Empty<TaskActivityLog>();
        private IReadOnlyList<ConflictInboxEntry> openConflicts = Array.Empty<ConflictInboxEntry>();
        private readonly Dictionary<Guid, TimeSpan> completedCycleTimes = new();

        private string search = "";
        private string owner = "";
        private string priority = "";
        private string type = "";
        private bool onlyOverdue;

        private readonly List<string> Categories = new() { "Hold", "Tool", "MES", "PM", "Investigation", "Follow-up" };
        private readonly List<string> Teams = new() { "PE", "Yield", "MES", "Maint", "Ops" };
        private readonly List<string> Shifts = new() { "Day", "Night" };

        private string category = "";
        private string team = "";
        private string shift = "";
        private bool onlyUnassigned;
        private int dueInHours;

        private string currentUser = "MES Eng";
        private string activePresetKey = "engineer";
        private bool filtersCollapsed = true;
        private bool syncInProgress;
        private bool showImageViewer;
        private string? viewerSrc;
        private string? viewerTitle;
        private Guid? expandedConflictId;
        private bool conflictsCollapsed = true;

        private Guid? moveTaskId;
        private bool showModal;
        private bool showDiscardPrompt;
        private bool isTaskModalEscapeRegistered;
        private bool isDraggingTask;
        private bool isTaskboardDragRegistered;
        private Guid? editingId;
        private Guid? draggingTaskId;
        private TaskDraft draft = new();
        private string modalBaselineState = string.Empty;
        private TaskEditorMode? editorMode;
        private ElementReference kanbanBoardRoot;

        private DotNetObjectReference<TaskBoard>? _dotnetRef;

        private bool IsMoveMode => moveTaskId != null;
        private bool IsQuickAddMode => editorMode == TaskEditorMode.QuickAdd;
        private bool IsDetailMode => editorMode == TaskEditorMode.Detail;

        private string MoveTaskTitle =>
            moveTaskId is null ? "" : (Tasks.FirstOrDefault(x => x.TaskId == moveTaskId.Value)?.Title ?? "");

        private IEnumerable<string> Owners =>
            Tasks.Select(t => t.Owner)
                 .Where(x => !string.IsNullOrWhiteSpace(x))
                 .Distinct()
                 .OrderBy(x => x);

        private readonly List<string> Types =
        [
            "Hold Disposition", "Tool Issue", "Data Recovery", "PM/Calibration", "Investigation", "Follow-up"
        ];

        private readonly List<BoardPreset> BoardPresets =
        [
            new("operator", "Operator", "Current shift and execution-focused tasks"),
            new("engineer", "Engineer", "MES engineering queue with due-soon visibility"),
            new("lead", "Lead", "Cross-team board overview and backlog health"),
            new("my-queue", "My Queue", "Tasks currently assigned to you")
        ];

        private readonly List<TaskTemplateDefinition> TaskTemplates =
        [
            new("hold-disposition", "Hold Disposition", "Hold disposition follow-up", "Hold Disposition", "Hold", "MES", "P1", 8, "Capture disposition decision, impacted lots, and owner handoff."),
            new("tool-recovery", "Tool Recovery", "Tool recovery action", "Tool Issue", "Tool", "Maint", "P1", 4, "Document failure symptoms, containment, and restart criteria."),
            new("data-recovery", "Data Recovery", "Data recovery request", "Data Recovery", "MES", "MES", "P2", 24, "List missing records, source system, and validation needed."),
            new("shift-handoff", "Shift Handoff", "Shift handoff item", "Follow-up", "Follow-up", "Ops", "P2", 12, "State what changed this shift, next action, and pending blockers.")
        ];

        private IEnumerable<TaskItem> FilteredTasks =>
            Tasks.Where(t =>
                (string.IsNullOrWhiteSpace(search) ||
                    (t.Title?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (t.ToolId?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (t.LotId?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (t.Owner?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                )
                && (string.IsNullOrWhiteSpace(owner) || t.Owner == owner)
                && (string.IsNullOrWhiteSpace(priority) || t.Priority == priority)
                && (string.IsNullOrWhiteSpace(type) || t.Type == type)
                && (!onlyOverdue || IsOverdue(t))
                && (string.IsNullOrWhiteSpace(category) || t.Category == category)
                && (string.IsNullOrWhiteSpace(team) || t.Team == team)
                && (string.IsNullOrWhiteSpace(shift) || t.Shift == shift)
                && (!onlyUnassigned || t.IsUnassigned)
                && (dueInHours <= 0 || (t.DueAt is not null && t.DueAt.Value <= DateTime.UtcNow.AddHours(dueInHours)))
            );

        private IEnumerable<BoardSummaryCard> SummaryCards => BuildBoardSummaryCards();
        private IReadOnlyList<string> TaskBoardHeroChips =>
        [
            "Offline-first collaboration",
            "Drag and drop workflow",
            $"{FilteredTasks.Count()} visible tasks",
            $"{openConflicts.Count} open conflicts"
        ];
        private IReadOnlyList<TaskBoardConflictViewModel> ConflictItems => openConflicts
            .Select(conflict => new TaskBoardConflictViewModel(
                conflict,
                GetConflictDetails(conflict),
                GetConflictSummary(conflict),
                expandedConflictId == conflict.ConflictId))
            .ToList();

        private BoardPreset? ActivePreset => BoardPresets.FirstOrDefault(x => x.Key == activePresetKey);

        protected override async Task OnInitializedAsync()
        {
            ApplyBoardPreset(activePresetKey);
            await ReloadTasksAsync();
        }

        private async Task ReloadTasksAsync()
        {
            Tasks.Clear();
            var allTasks = await TaskService.GetAllTasksAsync();
            Tasks.AddRange(allTasks);
            await LoadCompletedCycleTimesAsync(allTasks);
            openConflicts = await ConflictInboxService.GetOpenConflictsAsync();
            if (expandedConflictId is not null && openConflicts.All(x => x.ConflictId != expandedConflictId.Value))
            {
                expandedConflictId = null;
            }
        }

        private void ToggleFilters() => filtersCollapsed = !filtersCollapsed;

        private void ApplyBoardPreset(string presetKey)
        {
            activePresetKey = presetKey;

            search = string.Empty;
            priority = string.Empty;
            type = string.Empty;
            onlyOverdue = false;
            onlyUnassigned = false;
            dueInHours = 0;

            switch (presetKey)
            {
                case "operator":
                    owner = string.Empty;
                    category = string.Empty;
                    team = "Ops";
                    shift = GetCurrentShift();
                    dueInHours = 8;
                    break;
                case "lead":
                    owner = string.Empty;
                    category = string.Empty;
                    team = string.Empty;
                    shift = string.Empty;
                    break;
                case "my-queue":
                    owner = currentUser;
                    category = string.Empty;
                    team = string.Empty;
                    shift = string.Empty;
                    dueInHours = 24;
                    break;
                case "engineer":
                default:
                    owner = string.Empty;
                    category = string.Empty;
                    team = "MES";
                    shift = string.Empty;
                    dueInHours = 8;
                    break;
            }
        }

        private async Task SyncNowAsync()
        {
            if (syncInProgress)
            {
                return;
            }

            syncInProgress = true;
            try
            {
                await SyncOrchestrator.TriggerManualSyncAsync();
                await ReloadTasksAsync();
            }
            finally
            {
                syncInProgress = false;
            }
        }

        private string GetConflictSummary(ConflictInboxEntry conflict)
        {
            var fields = ParseConflictFields(conflict);
            return fields.Count == 0
                ? conflict.Message
                : $"{conflict.Message} Fields: {string.Join(", ", fields.Select(FormatFieldLabel))}";
        }

        private void ToggleConflictDetails(Guid conflictId)
        {
            expandedConflictId = expandedConflictId == conflictId ? null : conflictId;
        }

        private void ToggleConflicts()
        {
            conflictsCollapsed = !conflictsCollapsed;
        }

        private async Task ResolveKeepMineAsync(Guid conflictId)
        {
            await ConflictInboxService.ResolveKeepMineAsync(conflictId);
            expandedConflictId = null;
            await SyncOrchestrator.TriggerManualSyncAsync();
            await ReloadTasksAsync();
        }

        private async Task ResolveAcceptServerAsync(Guid conflictId)
        {
            await ConflictInboxService.ResolveAcceptServerAsync(conflictId);
            expandedConflictId = null;
            await ReloadTasksAsync();
        }

        private static IReadOnlyList<string> ParseConflictFields(ConflictInboxEntry conflict)
        {
            if (string.IsNullOrWhiteSpace(conflict.ConflictFieldsJson))
            {
                return Array.Empty<string>();
            }

            return JsonSerializer.Deserialize<List<string>>(conflict.ConflictFieldsJson) ?? new List<string>();
        }

        private static string FormatFieldLabel(string fieldName)
        {
            if (string.IsNullOrWhiteSpace(fieldName))
            {
                return "Unknown";
            }

            return fieldName switch
            {
                "Title" => "Title",
                "Status" => "Status",
                "Priority" => "Priority",
                "Owner" => "Owner",
                "ToolId" => "Tool ID",
                "LotId" => "Lot ID",
                "CreatedAt" => "Created At",
                "DueDate" => "Due Date",
                "ShortRemark" => "Notes",
                "Type" => "Type",
                "Category" => "Category",
                "Team" => "Team",
                "Shift" => "Shift",
                _ => fieldName
            };
        }

        private static ConflictDetails GetConflictDetails(ConflictInboxEntry conflict)
        {
            var conflictFields = ParseConflictFields(conflict)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var localTask = ParseLocalTask(conflict);
            var serverTask = ParseTaskPayload(conflict.ServerPayloadJson);

            if (string.Equals(conflict.OperationType, "Delete", StringComparison.OrdinalIgnoreCase))
            {
                return BuildDeleteConflictDetails(conflict, conflictFields, serverTask);
            }

            var rows = new List<ConflictFieldRow>
            {
                BuildRow("Title", localTask?.Title, serverTask?.Title, conflictFields),
                BuildRow("Status", localTask?.Status, serverTask?.Status, conflictFields),
                BuildRow("Priority", localTask?.Priority, serverTask?.Priority, conflictFields),
                BuildRow("Owner", localTask?.Owner, serverTask?.Owner, conflictFields),
                BuildRow("Tool ID", localTask?.ToolId, serverTask?.ToolId, conflictFields, "ToolId"),
                BuildRow("Lot ID", localTask?.LotId, serverTask?.LotId, conflictFields, "LotId"),
                BuildRow("Due Date", FormatDateValue(localTask?.DueDate), FormatDateValue(serverTask?.DueDate), conflictFields, "DueDate"),
                BuildRow("Type", localTask?.Type, serverTask?.Type, conflictFields),
                BuildRow("Category", localTask?.Category, serverTask?.Category, conflictFields),
                BuildRow("Team", localTask?.Team, serverTask?.Team, conflictFields),
                BuildRow("Shift", localTask?.Shift, serverTask?.Shift, conflictFields),
                BuildRow("Notes", localTask?.ShortRemark, serverTask?.ShortRemark, conflictFields, "ShortRemark")
            };

            return new ConflictDetails(
                string.IsNullOrWhiteSpace(conflict.OperationType) ? "Update" : conflict.OperationType,
                rows,
                conflictFields.ToList(),
                conflict.ServerRowVersion);
        }

        private static ConflictDetails BuildDeleteConflictDetails(
            ConflictInboxEntry conflict,
            HashSet<string> conflictFields,
            ClientTaskPayloadDto? serverTask)
        {
            var rows = new List<ConflictFieldRow>
            {
                new("Operation", "Delete task locally", serverTask is null ? "Server task unavailable" : "Task still exists on server", true),
                new("Server title", "--", GetDisplayValue(serverTask?.Title), false),
                new("Server status", "--", GetDisplayValue(serverTask?.Status), false),
                new("Server owner", "--", GetDisplayValue(serverTask?.Owner), false)
            };

            return new ConflictDetails("Delete", rows, conflictFields.ToList(), conflict.ServerRowVersion);
        }

        private static ClientTaskPayloadDto? ParseLocalTask(ConflictInboxEntry conflict)
        {
            if (string.IsNullOrWhiteSpace(conflict.LocalPayloadJson))
            {
                return null;
            }

            if (string.Equals(conflict.OperationType, "Delete", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var payload = JsonSerializer.Deserialize<TaskOutboxPayloadDto>(conflict.LocalPayloadJson);
            return payload is null
                ? null
                : new ClientTaskPayloadDto
                {
                    Title = payload.Title,
                    Status = payload.Status,
                    Priority = payload.Priority,
                    Owner = payload.Owner,
                    ToolId = payload.ToolId,
                    LotId = payload.LotId,
                    CreatedAt = payload.CreatedAt,
                    DueDate = payload.DueDate,
                    ShortRemark = payload.ShortRemark,
                    Type = payload.Type,
                    Category = payload.Category,
                    Team = payload.Team,
                    Shift = payload.Shift
                };
        }

        private static ClientTaskPayloadDto? ParseTaskPayload(string? payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ClientTaskPayloadDto>(payloadJson);
        }

        private static ConflictFieldRow BuildRow(string label, string? localValue, string? serverValue, HashSet<string> conflictFields, string? sourceField = null)
        {
            var fieldName = sourceField ?? label;
            var formattedLocal = GetDisplayValue(localValue);
            var formattedServer = GetDisplayValue(serverValue);
            var isDifferent = !string.Equals(formattedLocal, formattedServer, StringComparison.Ordinal);
            var isConflicted = conflictFields.Contains(fieldName);
            return new ConflictFieldRow(label, formattedLocal, formattedServer, isConflicted, isDifferent);
        }

        private static string GetDisplayValue(string? value)
            => string.IsNullOrWhiteSpace(value) ? "--" : value.Trim();

        private static string FormatDateValue(DateTime? value)
            => value.HasValue ? value.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "--";

        private bool IsMine(TaskItem t) =>
            string.Equals(t.Owner?.Trim(), currentUser, StringComparison.OrdinalIgnoreCase);

        private void BeginMove(Guid id)
        {
            moveTaskId = id;
        }

        private void CancelMove()
        {
            moveTaskId = null;
        }

        private async Task MoveTo(string colKey)
        {
            if (moveTaskId is null) return;
            await MoveTaskAsync(moveTaskId.Value, colKey, clearManualSelection: true);
        }

        private void OpenNewTask() => OpenNewTask("backlog");

        private void OpenNewTask(string status)
        {
            editingId = null;
            taskActivity = Array.Empty<TaskActivityLog>();
            draft = new TaskDraft
            {
                TemplateKey = "hold-disposition",
                Title = "",
                Type = Types.First(),
                Priority = "P2",
                Owner = Owners.FirstOrDefault() ?? currentUser,
                ToolId = "",
                LotId = "",
                Notes = "",
                Status = status,
                DueAt = null,
                Category = "MES",
                Team = "MES",
                Shift = "Day"
            };
            ApplyTemplate(draft.TemplateKey);
            showModal = true;
            showDiscardPrompt = false;
            editorMode = TaskEditorMode.QuickAdd;
            modalBaselineState = CaptureDraftState();
        }

        private async Task OpenEdit(Guid id)
        {
            var t = await TaskService.GetTaskByIdAsync(id);
            if (t is null)
            {
                return;
            }

            editingId = id;
            draft = new TaskDraft
            {
                Title = t.Title,
                Type = t.Type,
                Priority = t.Priority,
                Owner = t.Owner,
                ToolId = t.ToolId,
                LotId = t.LotId,
                Notes = t.ShortRemark,
                Status = t.Status,
                DueAt = t.DueAt,
                Category = t.Category,
                Team = t.Team,
                Shift = t.Shift,
                TemplateKey = string.Empty,
                Attachments = t.Attachments.Select(CloneAttachment).ToList()
            };

            taskActivity = await TaskService.GetTaskActivityAsync(id);
            showModal = true;
            showDiscardPrompt = false;
            editorMode = TaskEditorMode.Detail;
            modalBaselineState = CaptureDraftState();
        }

        private void CloseModal()
        {
            showModal = false;
            showDiscardPrompt = false;
            editingId = null;
            editorMode = null;
            modalBaselineState = string.Empty;
        }

        private void OpenFullTaskEditor()
        {
            editorMode = TaskEditorMode.Detail;
            showDiscardPrompt = false;
        }

        private void RequestCloseModal()
        {
            if (!showModal)
            {
                return;
            }

            if (IsDraftDirty())
            {
                showDiscardPrompt = true;
                return;
            }

            CloseModal();
        }

        private void KeepEditing()
        {
            showDiscardPrompt = false;
        }

        private void DiscardAndCloseModal()
        {
            CloseModal();
        }

        private async Task SaveTask()
        {
            if (string.IsNullOrWhiteSpace(draft.Title))
            {
                return;
            }

            if (editingId is null)
            {
                var created = new TaskItem
                {
                    TaskId = Guid.NewGuid(),
                    Title = draft.Title.Trim(),
                    Type = draft.Type,
                    Priority = draft.Priority,
                    Owner = draft.Owner,
                    ToolId = draft.ToolId?.Trim() ?? "",
                    LotId = draft.LotId?.Trim() ?? "",
                    ShortRemark = draft.Notes?.Trim() ?? "",
                    Status = draft.Status,
                    CreatedAt = DateTime.UtcNow,
                    DueDate = draft.DueAt,
                    Category = draft.Category,
                    Team = draft.Team,
                    Shift = draft.Shift,
                    Attachments = draft.Attachments.Select(CloneAttachment).ToList()
                };

                await TaskService.CreateTaskAsync(created, currentUser);
            }
            else
            {
                var existing = await TaskService.GetTaskByIdAsync(editingId.Value);
                if (existing is null)
                {
                    CloseModal();
                    return;
                }

                existing.Title = draft.Title.Trim();
                existing.Type = draft.Type;
                existing.Priority = draft.Priority;
                existing.Owner = draft.Owner;
                existing.ToolId = draft.ToolId?.Trim() ?? "";
                existing.LotId = draft.LotId?.Trim() ?? "";
                existing.ShortRemark = draft.Notes?.Trim() ?? "";
                existing.Status = draft.Status;
                existing.DueDate = draft.DueAt;
                existing.Category = draft.Category;
                existing.Team = draft.Team;
                existing.Shift = draft.Shift;
                existing.Attachments = draft.Attachments.Select(CloneAttachment).ToList();

                await TaskService.UpdateTaskAsync(existing, currentUser);
            }

            await ReloadTasksAsync();
            CloseModal();
        }

        private async Task Delete(Guid id)
        {
            await TaskService.DeleteTaskAsync(id, currentUser);
            if (moveTaskId == id) moveTaskId = null;
            await ReloadTasksAsync();
        }

        private bool IsOverdue(TaskItem t) => t.DueAt is not null && t.DueAt.Value < DateTime.UtcNow && t.Status != "done";

        private string PriorityBadge(string p) => p switch
        {
            "P0" => "bg-red",
            "P1" => "bg-orange",
            "P2" => "bg-blue",
            "P3" => "bg-secondary",
            _ => "bg-secondary"
        };

        private string FormatAge(DateTime createdAt)
        {
            var span = DateTime.UtcNow - createdAt;
            if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d {span.Hours}h";
            if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h {span.Minutes}m";
            return $"{Math.Max(span.Minutes, 0)}m";
        }

        private string CategoryBadge(string c) => c switch
        {
            "Hold" => "bg-red-lt",
            "Tool" => "bg-orange-lt",
            "MES" => "bg-blue-lt",
            "PM" => "bg-green-lt",
            "Investigation" => "bg-purple-lt",
            "Follow-up" => "bg-cyan-lt",
            _ => "bg-secondary-lt"
        };

        private async Task AssignToMe(Guid id)
        {
            var t = Tasks.FirstOrDefault(x => x.TaskId == id);
            if (t is null) return;

            t.Owner = currentUser;

            if (t.Status == "backlog")
            {
                t.Status = "inprogress";
            }

            await TaskService.UpdateTaskAsync(t, currentUser);
            await ReloadTasksAsync();
        }

        private void AssignDraftToMe()
        {
            draft.Owner = currentUser;
            if (draft.Status == "backlog")
                draft.Status = "inprogress";
        }

        private string GetFilterSummary()
        {
            var parts = new List<string>();

            if (ActivePreset is not null) parts.Add($"View: {ActivePreset.Label}");
            if (!string.IsNullOrWhiteSpace(search)) parts.Add($"Search: {search}");
            if (!string.IsNullOrWhiteSpace(owner)) parts.Add($"Owner: {owner}");
            if (!string.IsNullOrWhiteSpace(priority)) parts.Add($"Priority: {priority}");
            if (!string.IsNullOrWhiteSpace(type)) parts.Add($"Type: {type}");
            if (!string.IsNullOrWhiteSpace(team)) parts.Add($"Team: {team}");
            if (!string.IsNullOrWhiteSpace(shift)) parts.Add($"Shift: {shift}");
            if (onlyOverdue) parts.Add("Overdue only");

            return parts.Count == 0 ? "No active filters" : string.Join(" • ", parts);
        }

        private static string GetColumnSubtitle(string columnKey) => columnKey switch
        {
            "backlog" => "Queued and ready for triage",
            "inprogress" => "Actively being worked",
            "waiting" => "Blocked or waiting on input",
            "done" => "Completed and ready to review",
            _ => "Workflow column"
        };

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                _dotnetRef = DotNetObjectReference.Create(this);
            }

            if (showModal && IsDetailMode && !_notesPasteBound)
            {
                await JS.InvokeVoidAsync("taskboardPaste.initForElement", "tb-notes", _dotnetRef);
                _notesPasteBound = true;
            }

            if ((!showModal || !IsDetailMode) && _notesPasteBound)
            {
                _notesPasteBound = false;
            }

            if (showModal && !isTaskModalEscapeRegistered)
            {
                await JS.InvokeVoidAsync("taskboardModal.registerEscape", _dotnetRef);
                isTaskModalEscapeRegistered = true;
            }

            if (!showModal && isTaskModalEscapeRegistered)
            {
                await JS.InvokeVoidAsync("taskboardModal.unregisterEscape");
                isTaskModalEscapeRegistered = false;
            }

            if (!isTaskboardDragRegistered)
            {
                await JS.InvokeVoidAsync("taskboardDrag.init", kanbanBoardRoot, _dotnetRef);
                isTaskboardDragRegistered = true;
            }
            else
            {
                await JS.InvokeVoidAsync("taskboardDrag.refresh", kanbanBoardRoot);
            }
        }

        [JSInvokable]
        public Task RequestCloseTaskModalFromJs()
        {
            RequestCloseModal();
            StateHasChanged();
            return Task.CompletedTask;
        }

        [JSInvokable]
        public async Task OnPastedImage(string dataUrl, string mime)
        {
            if (!showModal) return;

            var saved = await SaveDataUrlToFileAsync(dataUrl, mime);
            saved.PreviewDataUrl = dataUrl;
            draft.Attachments.Add(saved);

            var marker = $"[Image: {saved.FileName}]";
            draft.Notes = string.IsNullOrWhiteSpace(draft.Notes)
                ? marker
                : draft.Notes.TrimEnd() + Environment.NewLine + marker;

            StateHasChanged();
        }

        private static async Task<TaskAttachment> SaveDataUrlToFileAsync(string dataUrl, string mime)
        {
            var comma = dataUrl.IndexOf(',');
            var b64 = (comma >= 0) ? dataUrl[(comma + 1)..] : dataUrl;
            var bytes = Convert.FromBase64String(b64);

            var ext = mime switch
            {
                "image/png" => ".png",
                "image/jpeg" => ".jpg",
                "image/webp" => ".webp",
                _ => ".img"
            };

            var dir = Path.Combine(FileSystem.AppDataDirectory, "task-attachments");
            Directory.CreateDirectory(dir);

            var savedName = $"paste_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}{ext}";
            var savedPath = Path.Combine(dir, savedName);

            await File.WriteAllBytesAsync(savedPath, bytes);

            return new TaskAttachment
            {
                AttachmentId = Guid.NewGuid(),
                FileName = savedName,
                StoragePath = savedPath,
                ContentType = mime,
                SizeBytes = bytes.LongLength,
                CreatedAt = DateTime.UtcNow
            };
        }

        private async Task PickAttachments()
        {
            var items = await AttachSvc.PickAndSaveAttachmentsAsync();
            foreach (var a in items)
            {
                draft.Attachments.Add(a);
            }

            showDiscardPrompt = false;
            StateHasChanged();
        }

        private void RemoveAttachment(Guid id)
        {
            var a = draft.Attachments.FirstOrDefault(x => x.AttachmentId == id);
            if (a is null) return;

            draft.Attachments.Remove(a);

            try
            {
                if (File.Exists(a.StoragePath))
                {
                    File.Delete(a.StoragePath);
                }
            }
            catch
            {
            }
        }

        [JSInvokable]
        public async Task OnTaskDragStateChanged(string? taskId, bool isActive)
        {
            draggingTaskId = Guid.TryParse(taskId, out var parsedTaskId) ? parsedTaskId : null;
            isDraggingTask = isActive;

            if (isActive && draggingTaskId.HasValue)
            {
                moveTaskId = draggingTaskId.Value;
            }
            else if (!isActive)
            {
                moveTaskId = null;
            }

            await InvokeAsync(StateHasChanged);
        }

        [JSInvokable]
        public async Task OnTaskDroppedFromJs(string taskId, string columnKey)
        {
            if (!Guid.TryParse(taskId, out var parsedTaskId))
            {
                return;
            }

            draggingTaskId = null;
            isDraggingTask = false;
            await MoveTaskAsync(parsedTaskId, columnKey, clearManualSelection: true);
            await InvokeAsync(StateHasChanged);
        }

        private async Task MoveTaskAsync(Guid taskId, string colKey, bool clearManualSelection)
        {
            var task = Tasks.FirstOrDefault(x => x.TaskId == taskId);
            if (task is null)
            {
                if (clearManualSelection)
                {
                    moveTaskId = null;
                }

                return;
            }

            if (string.Equals(task.Status, colKey, StringComparison.OrdinalIgnoreCase))
            {
                if (clearManualSelection)
                {
                    moveTaskId = null;
                }

                return;
            }

            task.Status = colKey;
            await TaskService.UpdateTaskAsync(task, currentUser);

            if (clearManualSelection)
            {
                moveTaskId = null;
            }

            await ReloadTasksAsync();
        }

        private bool IsDraftDirty()
        {
            return !string.Equals(modalBaselineState, CaptureDraftState(), StringComparison.Ordinal);
        }

        private string CaptureDraftState()
        {
            return JsonSerializer.Serialize(new
            {
                draft.TemplateKey,
                draft.Title,
                draft.Type,
                draft.Category,
                draft.Priority,
                draft.Owner,
                draft.Team,
                draft.Shift,
                draft.ToolId,
                draft.LotId,
                draft.Notes,
                draft.Status,
                draft.DueAt,
                Attachments = draft.Attachments
                    .Select(attachment => new
                    {
                        attachment.AttachmentId,
                        attachment.FileName,
                        attachment.StoragePath,
                        attachment.SizeBytes
                    })
                    .OrderBy(attachment => attachment.StoragePath, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            });
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
            if (bytes < 1024 * 1024 * 1024) return $"{bytes / 1024.0 / 1024.0:0.0} MB";
            return $"{bytes / 1024.0 / 1024.0 / 1024.0:0.0} GB";
        }

        private void OpenImageViewer(string src, string? title = null)
        {
            viewerSrc = src;
            viewerTitle = title;
            showImageViewer = true;
        }

        private void CloseImageViewer()
        {
            showImageViewer = false;
            viewerSrc = null;
            viewerTitle = null;
        }

        public async ValueTask DisposeAsync()
        {
            if (isTaskModalEscapeRegistered)
            {
                try
                {
                    await JS.InvokeVoidAsync("taskboardModal.unregisterEscape");
                }
                catch
                {
                }
            }

            if (isTaskboardDragRegistered)
            {
                try
                {
                    await JS.InvokeVoidAsync("taskboardDrag.dispose");
                }
                catch
                {
                }
            }

            _dotnetRef?.Dispose();
        }

        private static TaskAttachment CloneAttachment(TaskAttachment source)
        {
            return new TaskAttachment
            {
                AttachmentId = source.AttachmentId,
                TaskId = source.TaskId,
                FileName = source.FileName,
                StoragePath = source.StoragePath,
                ContentType = source.ContentType,
                SizeBytes = source.SizeBytes,
                CreatedAt = source.CreatedAt,
                PreviewDataUrl = source.PreviewDataUrl
            };
        }

        private async Task LoadCompletedCycleTimesAsync(IReadOnlyList<TaskItem> allTasks)
        {
            completedCycleTimes.Clear();

            var doneTasks = allTasks
                .Where(t => string.Equals(t.Status, "done", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (doneTasks.Count == 0)
            {
                return;
            }

            var metrics = await Task.WhenAll(doneTasks.Select(async task =>
            {
                var activity = await TaskService.GetTaskActivityAsync(task.TaskId);
                var completedAt = activity
                    .Where(x => string.Equals(x.ActionType, "StatusChanged", StringComparison.OrdinalIgnoreCase)
                                && string.Equals(x.NewValue, "done", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(x => x.CreatedAt)
                    .Select(x => (DateTime?)x.CreatedAt)
                    .FirstOrDefault();

                if (completedAt is null || completedAt <= task.CreatedAt)
                {
                    return (task.TaskId, Duration: (TimeSpan?)null);
                }

                return (task.TaskId, Duration: completedAt.Value - task.CreatedAt);
            }));

            foreach (var metric in metrics)
            {
                if (metric.Duration.HasValue)
                {
                    completedCycleTimes[metric.TaskId] = metric.Duration.Value;
                }
            }
        }

        private IEnumerable<BoardSummaryCard> BuildBoardSummaryCards()
        {
            var visible = FilteredTasks.ToList();
            var backlogAging = visible.Count(t => string.Equals(t.Status, "backlog", StringComparison.OrdinalIgnoreCase)
                                               && DateTime.UtcNow - t.CreatedAt >= TimeSpan.FromHours(24));
            var overdue = visible.Count(IsOverdue);
            var unassigned = visible.Count(t => t.IsUnassigned);
            var myQueue = visible.Count(t => string.Equals(t.Owner, currentUser, StringComparison.OrdinalIgnoreCase));

            var cycleValues = visible
                .Where(t => completedCycleTimes.TryGetValue(t.TaskId, out _))
                .Select(t => completedCycleTimes[t.TaskId])
                .ToList();

            yield return new BoardSummaryCard("Visible tasks", visible.Count.ToString(CultureInfo.InvariantCulture), "Tasks in the current board view");
            yield return new BoardSummaryCard("Backlog aging", backlogAging.ToString(CultureInfo.InvariantCulture), "Backlog items older than 24 hours");
            yield return new BoardSummaryCard("Overdue", overdue.ToString(CultureInfo.InvariantCulture), "Tasks past due and not done");
            yield return new BoardSummaryCard("Unassigned", unassigned.ToString(CultureInfo.InvariantCulture), "Tasks without an owner");
            yield return new BoardSummaryCard("My queue", myQueue.ToString(CultureInfo.InvariantCulture), "Tasks assigned to you in the current view");
            yield return new BoardSummaryCard("Avg cycle time", cycleValues.Count == 0 ? "--" : FormatDuration(cycleValues.Average(x => x.TotalHours)), "Created-to-done time for completed tasks");
        }

        private static string FormatDuration(double totalHours)
        {
            if (totalHours < 1)
            {
                return $"{Math.Round(totalHours * 60)}m";
            }

            if (totalHours < 24)
            {
                return $"{totalHours:0.0}h";
            }

            return $"{totalHours / 24:0.0}d";
        }

        private static string GetCurrentShift()
        {
            var localHour = DateTime.Now.Hour;
            return localHour is >= 7 and < 19 ? "Day" : "Night";
        }

        private void OnTemplateChanged(ChangeEventArgs args)
        {
            var templateKey = args.Value?.ToString() ?? string.Empty;
            draft.TemplateKey = templateKey;
            ApplyTemplate(templateKey);
        }

        private void ApplyTemplate(string templateKey)
        {
            var template = TaskTemplates.FirstOrDefault(x => x.Key == templateKey);
            if (template is null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(draft.Title))
            {
                draft.Title = template.DefaultTitle;
            }

            draft.Type = template.Type;
            draft.Category = template.Category;
            draft.Team = template.Team;
            draft.Priority = template.Priority;

            if (string.IsNullOrWhiteSpace(draft.Notes))
            {
                draft.Notes = template.DefaultNotes;
            }

            if (template.DefaultDueHours > 0)
            {
                draft.DueAt = DateTime.Now.AddHours(template.DefaultDueHours);
            }
        }

        private string GetTaskModalDialogClass()
        {
            return IsQuickAddMode
                ? "modal-dialog modal-lg modal-dialog-centered modal-dialog-scrollable taskboard-task-modal taskboard-task-modal-quick"
                : "modal-dialog modal-xl modal-dialog-centered modal-dialog-scrollable taskboard-task-modal taskboard-task-modal-detail";
        }

        private string GetTaskModalTitle()
        {
            if (editingId is not null)
            {
                return "Task Details";
            }

            return IsQuickAddMode ? "Quick Add Task" : "New Task";
        }

        private string GetTaskModalSubtitle()
        {
            if (editingId is not null)
            {
                return "Use the full workspace for notes, attachments, and handoff history.";
            }

            return IsQuickAddMode
                ? "Capture the essentials fast. Open the full editor only when you need more detail."
                : "Add deeper context, attachments, and handoff information before saving.";
        }

        private string GetPrimarySaveLabel()
        {
            return editingId is null ? "Create task" : "Save changes";
        }

        private sealed record KanbanColumn(string Key, string Title, string Color);
        private sealed record TaskTemplateDefinition(string Key, string Label, string DefaultTitle, string Type, string Category, string Team, string Priority, int DefaultDueHours, string DefaultNotes);
        private enum TaskEditorMode
        {
            QuickAdd,
            Detail
        }

        private sealed class TaskDraft
        {
            public string TemplateKey { get; set; } = "";
            public string Title { get; set; } = "";
            public string Type { get; set; } = "";
            public string Category { get; set; } = "MES";
            public string Priority { get; set; } = "P2";
            public string Owner { get; set; } = "";
            public string Team { get; set; } = "MES";
            public string Shift { get; set; } = "Day";
            public string ToolId { get; set; } = "";
            public string LotId { get; set; } = "";
            public string Notes { get; set; } = "";
            public string Status { get; set; } = "backlog";
            public DateTime? DueAt { get; set; }
            public List<TaskAttachment> Attachments { get; set; } = new();
        }
    }
}
