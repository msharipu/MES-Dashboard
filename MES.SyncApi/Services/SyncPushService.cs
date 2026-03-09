using MES.SyncApi.Contracts;
using MES.SyncApi.Data;
using MES.SyncApi.Domain;
using MES.SyncApi.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MES.SyncApi.Services;

public sealed class SyncPushService(
    SyncDbContext db,
    IOptions<SyncApiOptions> syncOptions,
    ILogger<SyncPushService> logger) : ISyncPushService
{
    private readonly SyncApiOptions _options = syncOptions.Value;

    public async Task<SyncPushResponseDto> PushTasksAsync(SyncPushRequestDto request, CancellationToken cancellationToken)
    {
        if (request.Changes.Count > _options.MaxBatchSize)
        {
            throw new InvalidOperationException($"Batch size {request.Changes.Count} exceeds max {_options.MaxBatchSize}.");
        }

        var response = new SyncPushResponseDto
        {
            BatchId = request.BatchId,
            ServerTimestampUtc = DateTime.UtcNow
        };

        foreach (var change in request.Changes)
        {
            var result = await ApplyChangeAsync(request.BatchId, change, cancellationToken);
            response.Results.Add(result);
        }

        return response;
    }

    private async Task<SyncOperationResultDto> ApplyChangeAsync(Guid batchId, TaskChangeDto change, CancellationToken cancellationToken)
    {
        try
        {
            var normalizedOp = (change.OperationType ?? string.Empty).Trim().ToLowerInvariant();
            return normalizedOp switch
            {
                "create" => await ApplyCreateAsync(batchId, change, cancellationToken),
                "update" => await ApplyUpdateAsync(batchId, change, cancellationToken),
                "delete" => await ApplyDeleteAsync(batchId, change, cancellationToken),
                _ => await RejectAsync(batchId, change, "Unsupported operation type.", cancellationToken)
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply sync change {OperationId}", change.OperationId);
            return await RejectAsync(batchId, change, "Unhandled server error.", cancellationToken);
        }
    }

    private async Task<SyncOperationResultDto> ApplyCreateAsync(Guid batchId, TaskChangeDto change, CancellationToken cancellationToken)
    {
        if (change.Task is null)
        {
            return await RejectAsync(batchId, change, "Create operation requires task payload.", cancellationToken);
        }

        var existing = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.TaskId == change.TaskId, cancellationToken);
        if (existing is not null)
        {
            return await ConflictAsync(
                batchId,
                change,
                "Task already exists.",
                existing.RowVersion,
                cancellationToken,
                serverTask: MapPayload(existing),
                resolutionType: "Manual");
        }

        var entity = MapTask(change.TaskId, change.Task);
        db.Tasks.Add(entity);
        await RemoveTaskTombstoneAsync(change.TaskId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await AppliedAsync(batchId, change, "Task created.", entity.RowVersion, cancellationToken);
    }

    private async Task<SyncOperationResultDto> ApplyUpdateAsync(Guid batchId, TaskChangeDto change, CancellationToken cancellationToken)
    {
        if (change.Task is null)
        {
            return await RejectAsync(batchId, change, "Update operation requires task payload.", cancellationToken);
        }

        var existing = await db.Tasks.FirstOrDefaultAsync(t => t.TaskId == change.TaskId, cancellationToken);
        if (existing is null)
        {
            return await RejectAsync(batchId, change, "Task not found for update.", cancellationToken);
        }

        if (!TryParseRowVersion(change.BaseRowVersion, out var baseVersion))
        {
            return await RejectAsync(batchId, change, "Update operation requires valid BaseRowVersion.", cancellationToken);
        }

        if (!existing.RowVersion.SequenceEqual(baseVersion))
        {
            return await ResolveUpdateConflictAsync(batchId, change, existing, cancellationToken);
        }

        ApplyTask(existing, change.Task);

        try
        {
            await RemoveTaskTombstoneAsync(change.TaskId, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return await AppliedAsync(batchId, change, "Task updated.", existing.RowVersion, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(existing).ReloadAsync(cancellationToken);
            return await ResolveUpdateConflictAsync(batchId, change, existing, cancellationToken);
        }
    }

    private async Task<SyncOperationResultDto> ResolveUpdateConflictAsync(
        Guid batchId,
        TaskChangeDto change,
        SyncTaskEntity serverTask,
        CancellationToken cancellationToken)
    {
        if (change.BaseTask is null || change.Task is null)
        {
            return await ConflictAsync(
                batchId,
                change,
                "Concurrent update requires manual resolution.",
                serverTask.RowVersion,
                cancellationToken,
                serverTask: MapPayload(serverTask),
                resolutionType: "Manual");
        }

        var clientChangedFields = GetChangedFields(change.BaseTask, change.Task);
        var serverPayload = MapPayload(serverTask);
        var serverChangedFields = GetChangedFields(change.BaseTask, serverPayload);
        var overlapping = clientChangedFields.Intersect(serverChangedFields, StringComparer.OrdinalIgnoreCase).ToList();

        if (overlapping.Count == 0)
        {
            ApplyChangedFields(serverTask, change.Task, clientChangedFields);

            try
            {
                await RemoveTaskTombstoneAsync(change.TaskId, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                return await AppliedAsync(
                    batchId,
                    change,
                    "Task updated with auto-merged non-overlapping fields.",
                    serverTask.RowVersion,
                    cancellationToken,
                    resolutionType: "AutoMerged");
            }
            catch (DbUpdateConcurrencyException)
            {
                await db.Entry(serverTask).ReloadAsync(cancellationToken);
            }
        }

        return await ConflictAsync(
            batchId,
            change,
            "Concurrent edits overlap on the same fields.",
            serverTask.RowVersion,
            cancellationToken,
            conflictFields: overlapping,
            serverTask: MapPayload(serverTask),
            resolutionType: "Manual");
    }

    private async Task<SyncOperationResultDto> ApplyDeleteAsync(Guid batchId, TaskChangeDto change, CancellationToken cancellationToken)
    {
        var existing = await db.Tasks.FirstOrDefaultAsync(t => t.TaskId == change.TaskId, cancellationToken);
        if (existing is null)
        {
            return await RejectAsync(batchId, change, "Task not found for delete.", cancellationToken);
        }

        if (!TryParseRowVersion(change.BaseRowVersion, out var baseVersion))
        {
            return await RejectAsync(batchId, change, "Delete operation requires valid BaseRowVersion.", cancellationToken);
        }

        if (!existing.RowVersion.SequenceEqual(baseVersion))
        {
            return await ConflictAsync(
                batchId,
                change,
                "RowVersion mismatch.",
                existing.RowVersion,
                cancellationToken,
                serverTask: MapPayload(existing),
                resolutionType: "Manual");
        }

        db.Tasks.Remove(existing);
        var attachments = await db.Attachments.Where(x => x.TaskId == change.TaskId).ToListAsync(cancellationToken);
        foreach (var attachment in attachments)
        {
            db.Tombstones.Add(new SyncTombstoneEntity
            {
                EntityType = "Attachment",
                EntityId = attachment.AttachmentId,
                DeletedAt = DateTime.UtcNow
            });
        }

        if (attachments.Count > 0)
        {
            db.Attachments.RemoveRange(attachments);
        }

        db.Tombstones.Add(new SyncTombstoneEntity
        {
            EntityType = "Task",
            EntityId = change.TaskId,
            DeletedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return await AppliedAsync(batchId, change, "Task deleted.", null, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return await ConflictAsync(
                batchId,
                change,
                "Concurrency conflict detected.",
                existing.RowVersion,
                cancellationToken,
                serverTask: MapPayload(existing),
                resolutionType: "Manual");
        }
    }

    private async Task RemoveTaskTombstoneAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var matches = await db.Tombstones.Where(t => t.EntityType == "Task" && t.EntityId == taskId).ToListAsync(cancellationToken);
        if (matches.Count > 0)
        {
            db.Tombstones.RemoveRange(matches);
        }
    }

    private async Task<SyncOperationResultDto> AppliedAsync(
        Guid batchId,
        TaskChangeDto change,
        string message,
        byte[]? serverVersion,
        CancellationToken cancellationToken,
        string? resolutionType = null)
    {
        var result = new SyncOperationResultDto
        {
            OperationId = change.OperationId,
            Outcome = SyncOutcomes.Applied,
            TaskId = change.TaskId,
            Message = message,
            ServerRowVersion = ToBase64(serverVersion),
            ResolutionType = resolutionType
        };

        await WriteAuditAsync(batchId, change, result, cancellationToken);
        return result;
    }

    private async Task<SyncOperationResultDto> ConflictAsync(
        Guid batchId,
        TaskChangeDto change,
        string message,
        byte[]? serverVersion,
        CancellationToken cancellationToken,
        IReadOnlyCollection<string>? conflictFields = null,
        TaskPayloadDto? serverTask = null,
        string? resolutionType = null)
    {
        var result = new SyncOperationResultDto
        {
            OperationId = change.OperationId,
            Outcome = SyncOutcomes.Conflict,
            TaskId = change.TaskId,
            Message = message,
            ServerRowVersion = ToBase64(serverVersion),
            ResolutionType = resolutionType,
            ServerTask = serverTask
        };

        if (conflictFields is not null)
        {
            result.ConflictFields.AddRange(conflictFields);
        }

        await WriteAuditAsync(batchId, change, result, cancellationToken);
        return result;
    }

    private async Task<SyncOperationResultDto> RejectAsync(Guid batchId, TaskChangeDto change, string message, CancellationToken cancellationToken)
    {
        var result = new SyncOperationResultDto
        {
            OperationId = change.OperationId,
            Outcome = SyncOutcomes.Rejected,
            TaskId = change.TaskId,
            Message = message
        };

        await WriteAuditAsync(batchId, change, result, cancellationToken);
        return result;
    }

    private async Task WriteAuditAsync(Guid batchId, TaskChangeDto change, SyncOperationResultDto result, CancellationToken cancellationToken)
    {
        db.AuditLogs.Add(new SyncAuditLogEntity
        {
            BatchId = batchId,
            OperationId = change.OperationId,
            EntityType = "Task",
            EntityId = change.TaskId,
            OperationType = change.OperationType,
            Outcome = result.Outcome,
            Actor = string.IsNullOrWhiteSpace(change.Actor) ? "Unknown" : change.Actor,
            Message = result.Message,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static SyncTaskEntity MapTask(Guid taskId, TaskPayloadDto payload)
    {
        return new SyncTaskEntity
        {
            TaskId = taskId,
            Title = payload.Title,
            Status = payload.Status,
            Priority = payload.Priority,
            Owner = payload.Owner,
            ToolId = payload.ToolId,
            LotId = payload.LotId,
            CreatedAt = payload.CreatedAt == default ? DateTime.UtcNow : payload.CreatedAt,
            DueDate = payload.DueDate,
            ShortRemark = payload.ShortRemark,
            Type = payload.Type,
            Category = payload.Category,
            Team = payload.Team,
            Shift = payload.Shift,
            UpdatedAt = DateTime.UtcNow
        };
    }

    private static void ApplyTask(SyncTaskEntity target, TaskPayloadDto payload)
    {
        target.Title = payload.Title;
        target.Status = payload.Status;
        target.Priority = payload.Priority;
        target.Owner = payload.Owner;
        target.ToolId = payload.ToolId;
        target.LotId = payload.LotId;
        target.CreatedAt = payload.CreatedAt == default ? target.CreatedAt : payload.CreatedAt;
        target.DueDate = payload.DueDate;
        target.ShortRemark = payload.ShortRemark;
        target.Type = payload.Type;
        target.Category = payload.Category;
        target.Team = payload.Team;
        target.Shift = payload.Shift;
        target.UpdatedAt = DateTime.UtcNow;
    }

    private static TaskPayloadDto MapPayload(SyncTaskEntity source)
    {
        return new TaskPayloadDto
        {
            Title = source.Title,
            Status = source.Status,
            Priority = source.Priority,
            Owner = source.Owner,
            ToolId = source.ToolId,
            LotId = source.LotId,
            CreatedAt = source.CreatedAt,
            DueDate = source.DueDate,
            ShortRemark = source.ShortRemark,
            Type = source.Type,
            Category = source.Category,
            Team = source.Team,
            Shift = source.Shift
        };
    }

    private static List<string> GetChangedFields(TaskPayloadDto baseline, TaskPayloadDto candidate)
    {
        var changed = new List<string>();

        if (!string.Equals(baseline.Title, candidate.Title, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Title));
        if (!string.Equals(baseline.Status, candidate.Status, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Status));
        if (!string.Equals(baseline.Priority, candidate.Priority, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Priority));
        if (!string.Equals(baseline.Owner, candidate.Owner, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Owner));
        if (!string.Equals(baseline.ToolId, candidate.ToolId, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.ToolId));
        if (!string.Equals(baseline.LotId, candidate.LotId, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.LotId));
        if (baseline.CreatedAt != candidate.CreatedAt) changed.Add(nameof(TaskPayloadDto.CreatedAt));
        if (baseline.DueDate != candidate.DueDate) changed.Add(nameof(TaskPayloadDto.DueDate));
        if (!string.Equals(baseline.ShortRemark, candidate.ShortRemark, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.ShortRemark));
        if (!string.Equals(baseline.Type, candidate.Type, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Type));
        if (!string.Equals(baseline.Category, candidate.Category, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Category));
        if (!string.Equals(baseline.Team, candidate.Team, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Team));
        if (!string.Equals(baseline.Shift, candidate.Shift, StringComparison.Ordinal)) changed.Add(nameof(TaskPayloadDto.Shift));

        return changed;
    }

    private static void ApplyChangedFields(SyncTaskEntity target, TaskPayloadDto source, IReadOnlyCollection<string> changedFields)
    {
        foreach (var field in changedFields)
        {
            switch (field)
            {
                case nameof(TaskPayloadDto.Title): target.Title = source.Title; break;
                case nameof(TaskPayloadDto.Status): target.Status = source.Status; break;
                case nameof(TaskPayloadDto.Priority): target.Priority = source.Priority; break;
                case nameof(TaskPayloadDto.Owner): target.Owner = source.Owner; break;
                case nameof(TaskPayloadDto.ToolId): target.ToolId = source.ToolId; break;
                case nameof(TaskPayloadDto.LotId): target.LotId = source.LotId; break;
                case nameof(TaskPayloadDto.CreatedAt): target.CreatedAt = source.CreatedAt; break;
                case nameof(TaskPayloadDto.DueDate): target.DueDate = source.DueDate; break;
                case nameof(TaskPayloadDto.ShortRemark): target.ShortRemark = source.ShortRemark; break;
                case nameof(TaskPayloadDto.Type): target.Type = source.Type; break;
                case nameof(TaskPayloadDto.Category): target.Category = source.Category; break;
                case nameof(TaskPayloadDto.Team): target.Team = source.Team; break;
                case nameof(TaskPayloadDto.Shift): target.Shift = source.Shift; break;
            }
        }

        target.UpdatedAt = DateTime.UtcNow;
    }

    private static string? ToBase64(byte[]? rowVersion)
    {
        return rowVersion is null || rowVersion.Length == 0 ? null : Convert.ToBase64String(rowVersion);
    }

    private static bool TryParseRowVersion(string? value, out byte[] rowVersion)
    {
        rowVersion = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            rowVersion = Convert.FromBase64String(value);
            return rowVersion.Length > 0;
        }
        catch
        {
            return false;
        }
    }
}

