using MES.SyncApi.Contracts;
using MES.SyncApi.Data;
using MES.SyncApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.SyncApi.Services;

public sealed class SyncPullService(SyncDbContext db, IOptions<SyncApiOptions> options) : ISyncPullService
{
    private readonly SyncApiOptions _options = options.Value;

    public async Task<SyncPullResponseDto> PullTasksAsync(SyncPullRequestDto request, CancellationToken cancellationToken)
    {
        var cursorUtc = ParseCursor(request.Cursor);
        var maxItems = Math.Clamp(request.MaxItems ?? _options.MaxPullItems, 1, _options.MaxPullItems);

        var tasks = await db.Tasks
            .AsNoTracking()
            .Where(t => t.UpdatedAt > cursorUtc)
            .OrderBy(t => t.UpdatedAt)
            .Take(maxItems)
            .ToListAsync(cancellationToken);

        var tombstones = await db.Tombstones
            .AsNoTracking()
            .Where(t => t.DeletedAt > cursorUtc && (t.EntityType == "Task" || t.EntityType == "Attachment"))
            .OrderBy(t => t.DeletedAt)
            .Take(maxItems)
            .ToListAsync(cancellationToken);

        var attachments = await db.Attachments
            .AsNoTracking()
            .Where(a => a.UpdatedAt > cursorUtc)
            .OrderBy(a => a.UpdatedAt)
            .Take(maxItems)
            .ToListAsync(cancellationToken);

        var response = new SyncPullResponseDto
        {
            ServerTimestampUtc = DateTime.UtcNow,
            Tasks = tasks.Select(t => new SyncTaskDeltaDto
            {
                TaskId = t.TaskId,
                Title = t.Title,
                Status = t.Status,
                Priority = t.Priority,
                Owner = t.Owner,
                ToolId = t.ToolId,
                LotId = t.LotId,
                CreatedAt = t.CreatedAt,
                DueDate = t.DueDate,
                ShortRemark = t.ShortRemark,
                Type = t.Type,
                Category = t.Category,
                Team = t.Team,
                Shift = t.Shift,
                UpdatedAt = t.UpdatedAt,
                RowVersion = Convert.ToBase64String(t.RowVersion)
            }).ToList(),
            Attachments = attachments.Select(a => new SyncAttachmentDeltaDto
            {
                AttachmentId = a.AttachmentId,
                TaskId = a.TaskId,
                FileName = a.FileName,
                MimeType = a.MimeType,
                SizeBytes = a.SizeBytes,
                ContentHashSha256 = a.ContentHashSha256,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            }).ToList(),
            Tombstones = tombstones.Select(t => new SyncTombstoneDeltaDto
            {
                EntityType = t.EntityType,
                EntityId = t.EntityId,
                DeletedAt = t.DeletedAt
            }).ToList()
        };

        var latestUtc = new[]
            {
                response.Tasks.Select(x => x.UpdatedAt).DefaultIfEmpty(cursorUtc).Max(),
                response.Attachments.Select(x => x.UpdatedAt).DefaultIfEmpty(cursorUtc).Max(),
                response.Tombstones.Select(x => x.DeletedAt).DefaultIfEmpty(cursorUtc).Max()
            }
            .Max();

        response.NextCursor = latestUtc.Ticks.ToString();
        response.HasMore = response.Tasks.Count == maxItems || response.Attachments.Count == maxItems || response.Tombstones.Count == maxItems;

        return response;
    }

    private static DateTime ParseCursor(string? cursor)
    {
        if (long.TryParse(cursor, out var ticks) && ticks > 0)
        {
            return new DateTime(ticks, DateTimeKind.Utc);
        }

        return DateTime.MinValue;
    }
}
