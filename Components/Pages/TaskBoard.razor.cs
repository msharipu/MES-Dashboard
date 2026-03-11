using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MauiApp1;
using MauiApp1.Models;
using MauiApp1.Services;
using System.Text.Json;

namespace MauiApp1.Components.Pages
{
    public partial class TaskBoard : IDisposable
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

        private string search = "";
        private string owner = "";
        private string priority = "";
        private string type = "";
        private bool onlyOverdue;

        public string Category { get; set; } = "MES";
        public string Shift { get; set; } = "Day";
        public string Team { get; set; } = "MES";

        private readonly List<string> Categories = new() { "Hold", "Tool", "MES", "PM", "Investigation", "Follow-up" };
        private readonly List<string> Teams = new() { "PE", "Yield", "MES", "Maint", "Ops" };
        private readonly List<string> Shifts = new() { "Day", "Night" };

        private string category = "";
        private string team = "";
        private string shift = "";
        private bool onlyUnassigned;
        private int dueInHours;

        private string currentUser = "MES Eng";
        private bool filtersCollapsed;
        private bool syncInProgress;
        private bool showImageViewer;
        private string? viewerSrc;
        private string? viewerTitle;

        private Guid? moveTaskId;
        private string? hoverCol;
        private bool showModal;
        private Guid? editingId;
        private TaskDraft draft = new();

        private DotNetObjectReference<TaskBoard>? _dotnetRef;

        private bool IsMoveMode => moveTaskId != null;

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

        protected override async Task OnInitializedAsync()
        {
            await ReloadTasksAsync();
        }

        public void Dispose()
        {
            _dotnetRef?.Dispose();
        }

        private async Task ReloadTasksAsync()
        {
            Tasks.Clear();
            var allTasks = await TaskService.GetAllTasksAsync();
            Tasks.AddRange(allTasks);
            openConflicts = await ConflictInboxService.GetOpenConflictsAsync();
        }

        private void ToggleFilters() => filtersCollapsed = !filtersCollapsed;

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
                : $"{conflict.Message} Fields: {string.Join(", ", fields)}";
        }

        private async Task ResolveKeepMineAsync(Guid conflictId)
        {
            await ConflictInboxService.ResolveKeepMineAsync(conflictId);
            await SyncOrchestrator.TriggerManualSyncAsync();
            await ReloadTasksAsync();
        }

        private async Task ResolveAcceptServerAsync(Guid conflictId)
        {
            await ConflictInboxService.ResolveAcceptServerAsync(conflictId);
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

            var t = Tasks.FirstOrDefault(x => x.TaskId == moveTaskId.Value);
            if (t is null)
            {
                moveTaskId = null;
                return;
            }

            t.Status = colKey;
            await TaskService.UpdateTaskAsync(t, currentUser);
            moveTaskId = null;
            await ReloadTasksAsync();
        }

        private void OpenNewTask() => OpenNewTask("backlog");

        private void OpenNewTask(string status)
        {
            editingId = null;
            taskActivity = Array.Empty<TaskActivityLog>();
            draft = new TaskDraft
            {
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
            showModal = true;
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
                Attachments = t.Attachments.Select(CloneAttachment).ToList()
            };

            taskActivity = await TaskService.GetTaskActivityAsync(id);
            showModal = true;
        }

        private void CloseModal()
        {
            showModal = false;
            editingId = null;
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

            if (!string.IsNullOrWhiteSpace(search)) parts.Add($"Search: {search}");
            if (!string.IsNullOrWhiteSpace(owner)) parts.Add($"Owner: {owner}");
            if (!string.IsNullOrWhiteSpace(priority)) parts.Add($"Priority: {priority}");
            if (!string.IsNullOrWhiteSpace(type)) parts.Add($"Type: {type}");
            if (onlyOverdue) parts.Add("Overdue only");

            return parts.Count == 0 ? "No active filters" : string.Join(" • ", parts);
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                _dotnetRef = DotNetObjectReference.Create(this);
            }

            if (showModal && !_notesPasteBound)
            {
                await JS.InvokeVoidAsync("taskboardPaste.initForElement", "tb-notes", _dotnetRef);
                _notesPasteBound = true;
            }

            if (!showModal && _notesPasteBound)
            {
                _notesPasteBound = false;
            }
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
                // Best effort cleanup for local files.
            }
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

        private sealed record KanbanColumn(string Key, string Title, string Color);

        private sealed class TaskDraft
        {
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


