using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp1.Components.Pages
{
    public partial class TaskBoard
    {
        //[Inject]
        //IImageAttachmentService ImageSvc { get; set; }
        private readonly List<KanbanColumn> Columns = new()
        {
            new("backlog",    "Backlog",     "#8b95a5"),
            new("inprogress", "In Progress", "#3b82f6"),
            new("waiting",    "Waiting",     "#f59e0b"),
            new("done",       "Done",        "#22c55e"),
        };

        private bool _notesPasteBound;
        private List<TaskCard> Tasks = new();

        private string search = "";
        private string owner = "";
        private string priority = "";
        private string type = "";
        private bool onlyOverdue = false;

        public string Category { get; set; } = "MES";     // Hold / Tool / MES / PM / Investigation / Follow-up
        public string Shift { get; set; } = "Day";        // Day / Night
        public string Team { get; set; } = "MES";         // PE / Yield / MES / Maint / Ops
        //public bool IsUnassigned => string.IsNullOrWhiteSpace(owner);

        private List<string> Categories = new() { "Hold", "Tool", "MES", "PM", "Investigation", "Follow-up" };
        private List<string> Teams = new() { "PE", "Yield", "MES", "Maint", "Ops" };
        private List<string> Shifts = new() { "Day", "Night" };

        // New filters
        private string category = "";
        private string team = "";
        private string shift = "";
        private bool onlyUnassigned = false;
        private int dueInHours = 0; // 0 = off

        // TODO: later replace with actual login / AD name
        private string currentUser = "MES Eng";
        private bool filtersCollapsed = false;
        private bool showImageViewer;
        private string? viewerSrc;
        private string? viewerTitle;

        private void ToggleFilters()
        {
            filtersCollapsed = !filtersCollapsed;
        }


        private bool IsMine(TaskCard t) =>
            string.Equals(t.Owner?.Trim(), currentUser, StringComparison.OrdinalIgnoreCase);

        private bool IsUnassigned(TaskCard t) =>
            string.IsNullOrWhiteSpace(t.Owner);


        private IEnumerable<string> Owners =>
            Tasks.Select(t => t.Owner)
                 .Where(x => !string.IsNullOrWhiteSpace(x))
                 .Distinct()
                 .OrderBy(x => x);

        private List<string> Types = new()
    {
        "Hold Disposition", "Tool Issue", "Data Recovery", "PM/Calibration", "Investigation", "Follow-up"
    };

        private IEnumerable<TaskCard> FilteredTasks =>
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
                && (dueInHours <= 0 || (t.DueAt is not null && t.DueAt.Value <= DateTime.Now.AddHours(dueInHours)))

            );

        // Pick & Drop state
        private Guid? moveTaskId;
        private string? hoverCol; // optional if you want hover via clicks later

        private bool IsMoveMode => moveTaskId != null;

        private string MoveTaskTitle =>
            moveTaskId is null ? "" : (Tasks.FirstOrDefault(x => x.Id == moveTaskId.Value)?.Title ?? "");

        // Modal
        private bool showModal;
        private Guid? editingId;
        private TaskDraft draft = new();

        protected override void OnInitialized()
        {
            var now = DateTime.Now;
            Tasks = new List<TaskCard>
        {
            new() {
                Id = Guid.NewGuid(),
                Title = "Investigate tool OF after comms loss",
                Type = "Tool Issue",
                Priority = "P0",
                Owner = "Shift PE",
                ToolId = "ACS02",
                LotId = "",
                Status = "inprogress",
                CreatedAt = now.AddHours(-3),
                DueAt = now.AddHours(2),
                Notes = "Check CEIS MSG logs. Verify host command queue and EQ event sequence."
            },
            new() {
                Id = Guid.NewGuid(),
                Title = "Disposition approval for HOLD lots (A03)",
                Type = "Hold Disposition",
                Priority = "P1",
                Owner = "Yield Eng",
                ToolId = "",
                LotId = "LOT-1088",
                Status = "waiting",
                CreatedAt = now.AddHours(-10),
                DueAt = now.AddHours(-1),
                Notes = "Awaiting disposition from customer. Prepare summary with defect map screenshot."
            },
            new() {
                Id = Guid.NewGuid(),
                Title = "Recover missing WIP transaction (automation gap)",
                Type = "Data Recovery",
                Priority = "P1",
                Owner = "MES Eng",
                ToolId = "DBD101",
                LotId = "LOT-1022",
                Status = "backlog",
                CreatedAt = now.AddDays(-1).AddHours(-2),
                DueAt = now.AddHours(6),
                Notes = "Verify service call sequence; re-run transaction with correct timestamp."
            },
            new() {
                Id = Guid.NewGuid(),
                Title = "PM checklist verification",
                Type = "PM/Calibration",
                Priority = "P2",
                Owner = "Maintenance",
                ToolId = "ACS301",
                LotId = "",
                Status = "done",
                CreatedAt = now.AddDays(-2),
                DueAt = null,
                Notes = "Completed. Logged in PM system."
            },
        };
        }

        // Pick & Drop
        private void BeginMove(Guid id)
        {
            moveTaskId = id;
        }

        private void CancelMove()
        {
            moveTaskId = null;
        }

        private void MoveTo(string colKey)
        {
            if (moveTaskId is null) return;

            var t = Tasks.FirstOrDefault(x => x.Id == moveTaskId.Value);
            if (t is not null)
            {
                t.Status = colKey;
                StateHasChanged();
            }

            moveTaskId = null;
        }

        // Modal actions
        private void OpenNewTask() => OpenNewTask("backlog");

        private void OpenNewTask(string status)
        {
            editingId = null;
            draft = new TaskDraft
            {
                Title = "",
                Type = Types.First(),
                Priority = "P2",
                Owner = Owners.FirstOrDefault() ?? "Shift PE",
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

        private void OpenEdit(Guid id)
        {
            var t = Tasks.First(x => x.Id == id);
            editingId = id;
            draft = new TaskDraft
            {
                Title = t.Title,
                Type = t.Type,
                Priority = t.Priority,
                Owner = t.Owner,
                ToolId = t.ToolId,
                LotId = t.LotId,
                Notes = t.Notes,
                Status = t.Status,
                DueAt = t.DueAt,
                Category = t.Category,
                Team = t.Team,
                Shift = t.Shift,
                Attachments = t.Attachments
            };
            showModal = true;
        }

        private void CloseModal()
        {
            showModal = false;
            editingId = null;
        }

        private void SaveTask()
        {
            if (string.IsNullOrWhiteSpace(draft.Title)) return;

            if (editingId is null)
            {
                Tasks.Insert(0, new TaskCard
                {
                    Id = Guid.NewGuid(),
                    Title = draft.Title.Trim(),
                    Type = draft.Type,
                    Priority = draft.Priority,
                    Owner = draft.Owner,
                    ToolId = draft.ToolId?.Trim() ?? "",
                    LotId = draft.LotId?.Trim() ?? "",
                    Notes = draft.Notes?.Trim() ?? "",
                    Status = draft.Status,
                    CreatedAt = DateTime.Now,
                    DueAt = draft.DueAt,
                    Category = draft.Category,
                    Team = draft.Team,
                    Shift = draft.Shift,
                    Attachments = draft.Attachments
                });
            }
            else
            {
                var t = Tasks.First(x => x.Id == editingId.Value);
                t.Title = draft.Title.Trim();
                t.Type = draft.Type;
                t.Priority = draft.Priority;
                t.Owner = draft.Owner;
                t.ToolId = draft.ToolId?.Trim() ?? "";
                t.LotId = draft.LotId?.Trim() ?? "";
                t.Notes = draft.Notes?.Trim() ?? "";
                t.Status = draft.Status;
                t.DueAt = draft.DueAt;
                t.Category = draft.Category;
                t.Team = draft.Team;
                t.Shift = draft.Shift;
                t.Attachments = draft.Attachments;

            }

            CloseModal();
        }

        private void Delete(Guid id)
        {
            var t = Tasks.FirstOrDefault(x => x.Id == id);
            if (t is not null) Tasks.Remove(t);
            if (moveTaskId == id) moveTaskId = null;
        }

        // Helpers
        private bool IsOverdue(TaskCard t) => t.DueAt is not null && t.DueAt.Value < DateTime.Now && t.Status != "done";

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
            var span = DateTime.Now - createdAt;
            if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d {span.Hours}h";
            if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h {span.Minutes}m";
            return $"{span.Minutes}m";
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

        private void AssignToMe(Guid id)
        {
            var t = Tasks.FirstOrDefault(x => x.Id == id);
            if (t is null) return;

            t.Owner = currentUser;

            // Nice default: if unassigned tasks were in backlog, push to inprogress when claimed
            if (t.Status == "backlog")
                t.Status = "inprogress";

            StateHasChanged();
        }

        private void AssignDraftToMe()
        {
            draft.Owner = currentUser;

            // if draft was unassigned and status backlog, suggest in progress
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

        //private async Task AddImages()
        //{
        //    try
        //    {
        //        var picked = await ImageSvc.PickAndSaveImagesAsync();
        //        foreach (var p in picked)
        //            draft.Images.Add(p);

        //        StateHasChanged();
        //    }
        //    catch (Exception ex)
        //    {
        //        // Don’t let picker failure crash the app
        //        Console.WriteLine("Pick image failed: " + ex);
        //    }
        //}

        //private void RemoveImage(TaskImageAttachment img)
        //{
        //    draft.Images.Remove(img);

        //    // Optional: also delete from disk
        //    try
        //    {
        //        if (!string.IsNullOrWhiteSpace(img.FilePath) && File.Exists(img.FilePath))
        //            File.Delete(img.FilePath);
        //    }
        //    catch { /* ignore */ }
        //}

        private DotNetObjectReference<TaskBoard>? _dotnetRef;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
                _dotnetRef = DotNetObjectReference.Create(this);

            // Bind paste handler when modal opens and textarea exists
            if (showModal && !_notesPasteBound)
            {
                await JS.InvokeVoidAsync("taskboardPaste.initForElement", "tb-notes", _dotnetRef);
                _notesPasteBound = true;
            }

            // Reset when modal closes so next open binds again
            if (!showModal && _notesPasteBound)
                _notesPasteBound = false;
        }


        [JSInvokable]
        public async Task OnPastedImage(string dataUrl, string mime)
        {
            if (!showModal) return;

            // Save to disk (your existing flow)
            var saved = await SaveDataUrlToFileAsync(dataUrl, mime);

            // IMPORTANT: keep preview for UI rendering in WebView
            saved.PreviewDataUrl = dataUrl;

            draft.Attachments.Add(saved);

            // Optional: also insert a readable marker line in notes
            var marker = $"[Image: {saved.FileName}]";
            draft.Notes = string.IsNullOrWhiteSpace(draft.Notes)
                ? marker
                : draft.Notes.TrimEnd() + Environment.NewLine + marker;

            StateHasChanged();
        }


        private async Task<TaskAttachment> SaveDataUrlToFileAsync(string dataUrl, string mime)
        {
            // dataUrl: "data:image/png;base64,AAAA..."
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

            var savedName = $"paste_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}{ext}";
            var savedPath = Path.Combine(dir, savedName);

            await File.WriteAllBytesAsync(savedPath, bytes);

            return new TaskAttachment
            {
                Id = Guid.NewGuid(),
                FileName = savedName,
                FilePath = savedPath,
                ContentType = mime,
                SizeBytes = bytes.LongLength
            };
        }

        private async Task PickAttachments()
        {
            var items = await AttachSvc.PickAndSaveAttachmentsAsync();
            foreach (var a in items)
                draft.Attachments.Add(a);

            StateHasChanged();
        }

        private void RemoveAttachment(Guid id)
        {
            var a = draft.Attachments.FirstOrDefault(x => x.Id == id);
            if (a is null) return;

            draft.Attachments.Remove(a);

            // Optional: delete file copy
            try { if (File.Exists(a.FilePath)) File.Delete(a.FilePath); } catch { }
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



        private sealed record KanbanColumn(string Key, string Title, string Color);

        private sealed class TaskCard
        {
            public Guid Id { get; set; }
            public string Title { get; set; } = "";
            public string Type { get; set; } = "";
            public string Category { get; set; } = "MES";
            public string Priority { get; set; } = "P2";
            public int PriorityRank => Priority switch { "P0" => 0, "P1" => 1, "P2" => 2, "P3" => 3, _ => 9 };
            public string Owner { get; set; } = "";
            public string Team { get; set; } = "MES";
            public string Shift { get; set; } = "Day";
            public string ToolId { get; set; } = "";
            public string LotId { get; set; } = "";
            public string Status { get; set; } = "backlog";
            public DateTime CreatedAt { get; set; }
            public DateTime? DueAt { get; set; }
            public string Notes { get; set; } = "";
            public bool IsUnassigned => string.IsNullOrWhiteSpace(Owner);
            //public List<TaskImageAttachment> Images { get; set; } = new();
            public List<TaskAttachment> Attachments { get; set; } = new();


        }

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
            //public List<TaskImageAttachment> Images { get; set; } = new();
            public List<TaskAttachment> Attachments { get; set; } = new();


        }



        //public sealed class TaskImageAttachment
        //{
        //    public string FilePath { get; set; } = "";    // saved file path (AppDataDirectory)
        //    public string? PreviewDataUrl { get; set; } = ""; // base64 preview for WebView
        //    public string FileName { get; set; } = "";
        //}

        

       

    }

    
}
