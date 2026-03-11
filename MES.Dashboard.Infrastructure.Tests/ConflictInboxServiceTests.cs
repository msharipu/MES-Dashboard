using System.Text.Json;
using MES.Dashboard.Application.Tasks.Contracts;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Tasks;
using MES.Dashboard.Application.Interfaces.Services;
using DomainTask = MES.Dashboard.Domain.Tasks.Task;

namespace MES.Dashboard.Infrastructure.Tests;

public sealed class ConflictInboxServiceTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "mes-dashboard-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task StoreConflictAsync_ReplacesExistingOpenConflictForTask()
    {
        Directory.CreateDirectory(_tempRoot);
        var database = new DatabaseService(new TestAppDataPathProvider(_tempRoot));
        var outbox = new OutboxService();
        var sut = new ConflictInboxService(database, outbox);

        var taskId = Guid.NewGuid();
        await sut.StoreConflictAsync(new ConflictInboxEntry
        {
            ConflictId = Guid.NewGuid(),
            TaskId = taskId,
            Status = "Open",
            OperationType = "Update",
            Message = "first",
            LocalPayloadJson = "{}",
            CreatedAt = DateTime.UtcNow
        });

        await sut.StoreConflictAsync(new ConflictInboxEntry
        {
            ConflictId = Guid.NewGuid(),
            TaskId = taskId,
            Status = "Open",
            OperationType = "Update",
            Message = "second",
            LocalPayloadJson = "{}",
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        });

        var conflicts = await sut.GetOpenConflictsAsync();
        Assert.Single(conflicts);
        Assert.Equal("second", conflicts[0].Message);
    }

    [Fact]
    public async Task ResolveKeepMineAsync_RequeuesTaskOutboxAgainstServerVersion()
    {
        Directory.CreateDirectory(_tempRoot);
        var database = new DatabaseService(new TestAppDataPathProvider(_tempRoot));
        var outbox = new OutboxService();
        var conflictService = new ConflictInboxService(database, outbox);
        var repository = new MES.Dashboard.Infrastructure.Persistence.Repositories.TaskRepository(database);

        var taskId = Guid.NewGuid();
        await repository.CreateTaskAsync(new DomainTask
        {
            TaskId = taskId,
            Title = "Owner conflict",
            Owner = "MES Eng",
            CreatedAt = DateTime.UtcNow,
            ServerRowVersion = "rv-old"
        }, new OutboxEntry
        {
            OutboxId = Guid.NewGuid(),
            EntityType = "Task",
            EntityId = taskId,
            OperationType = "Update",
            PayloadJson = "{}",
            CreatedAt = DateTime.UtcNow
        });

        var serverPayload = JsonSerializer.Serialize(new ClientTaskPayloadDto
        {
            Title = "Owner conflict",
            Status = "backlog",
            Priority = "P2",
            Owner = "Shift Lead",
            ToolId = string.Empty,
            LotId = string.Empty,
            CreatedAt = DateTime.UtcNow,
            ShortRemark = string.Empty,
            Type = "Hold Disposition",
            Category = "MES",
            Team = "MES",
            Shift = "Day"
        });

        var conflictId = Guid.NewGuid();
        await conflictService.StoreConflictAsync(new ConflictInboxEntry
        {
            ConflictId = conflictId,
            TaskId = taskId,
            Status = "Open",
            OperationType = "Update",
            Message = "owner conflict",
            LocalPayloadJson = "{}",
            ServerPayloadJson = serverPayload,
            ServerRowVersion = "rv-new",
            Actor = "MES Eng",
            CreatedAt = DateTime.UtcNow
        });

        await conflictService.ResolveKeepMineAsync(conflictId);

        var conn = await database.GetConnectionAsync();
        var outboxRows = await conn.QueryAsync<MES.Dashboard.Infrastructure.Persistence.Models.OutboxItem>("SELECT * FROM Outbox WHERE EntityId = ?", taskId);
        var resolvedStatus = await conn.ExecuteScalarAsync<string>("SELECT Status FROM ConflictInbox WHERE ConflictId = ?", conflictId);

        Assert.Single(outboxRows);
        Assert.Equal("ResolvedKeepMine", resolvedStatus);
        Assert.Equal("Update", outboxRows[0].OperationType);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
            {
                Directory.Delete(_tempRoot, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
