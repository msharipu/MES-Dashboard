using MES.SyncApi.Contracts;
using MES.SyncApi.Domain;
using MES.SyncApi.Services;
using Microsoft.EntityFrameworkCore;

namespace MES.SyncApi.Tests;

public sealed class SyncPushServiceTests
{
    [Fact]
    public async Task PushTasksAsync_ReturnsConflict_WhenOverlappingFieldsAreEdited()
    {
        await using var db = TestSupport.CreateInMemoryDb(nameof(PushTasksAsync_ReturnsConflict_WhenOverlappingFieldsAreEdited));
        db.Tasks.Add(new SyncTaskEntity
        {
            TaskId = Guid.NewGuid(),
            Title = "Server title",
            Status = "backlog",
            Priority = "P2",
            Owner = "Mike",
            ToolId = "TOOL-1",
            LotId = "LOT-1",
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            DueDate = DateTime.UtcNow.AddDays(1),
            ShortRemark = "server note",
            Type = "Investigation",
            Category = "MES",
            Team = "MES",
            Shift = "Day",
            UpdatedAt = DateTime.UtcNow,
            RowVersion = [1]
        });
        await db.SaveChangesAsync();

        var existing = await db.Tasks.SingleAsync();
        var originalRowVersion = Convert.ToBase64String(existing.RowVersion);
        existing.Status = "inprogress";
        existing.Owner = "ServerUser";
        existing.UpdatedAt = DateTime.UtcNow;
        existing.RowVersion = [2];
        await db.SaveChangesAsync();

        var service = new SyncPushService(db, TestSupport.CreateOptions(), TestSupport.CreateLogger<SyncPushService>());
        var request = new SyncPushRequestDto
        {
            BatchId = Guid.NewGuid(),
            ClientId = "test-client",
            Changes =
            [
                new TaskChangeDto
                {
                    OperationId = Guid.NewGuid(),
                    OperationType = "Update",
                    TaskId = existing.TaskId,
                    Actor = "ClientUser",
                    BaseRowVersion = originalRowVersion,
                    Task = new TaskPayloadDto
                    {
                        Title = existing.Title,
                        Status = "done",
                        Priority = existing.Priority,
                        Owner = "ClientUser",
                        ToolId = existing.ToolId,
                        LotId = existing.LotId,
                        CreatedAt = existing.CreatedAt,
                        DueDate = existing.DueDate,
                        ShortRemark = existing.ShortRemark,
                        Type = existing.Type,
                        Category = existing.Category,
                        Team = existing.Team,
                        Shift = existing.Shift
                    },
                    BaseTask = new TaskPayloadDto
                    {
                        Title = existing.Title,
                        Status = "backlog",
                        Priority = existing.Priority,
                        Owner = "Mike",
                        ToolId = existing.ToolId,
                        LotId = existing.LotId,
                        CreatedAt = existing.CreatedAt,
                        DueDate = existing.DueDate,
                        ShortRemark = existing.ShortRemark,
                        Type = existing.Type,
                        Category = existing.Category,
                        Team = existing.Team,
                        Shift = existing.Shift
                    }
                }
            ]
        };

        var response = await service.PushTasksAsync(request, CancellationToken.None);
        var result = Assert.Single(response.Results);

        Assert.Equal(SyncOutcomes.Conflict, result.Outcome);
        Assert.Contains(nameof(TaskPayloadDto.Status), result.ConflictFields);
        Assert.Contains(nameof(TaskPayloadDto.Owner), result.ConflictFields);
    }

    [Fact]
    public async Task PushTasksAsync_AcceptsLargeBatchWithinLimit()
    {
        await using var db = TestSupport.CreateInMemoryDb(nameof(PushTasksAsync_AcceptsLargeBatchWithinLimit));
        var options = TestSupport.CreateOptions(x => x.MaxBatchSize = 250);
        var service = new SyncPushService(db, options, TestSupport.CreateLogger<SyncPushService>());

        var request = new SyncPushRequestDto
        {
            BatchId = Guid.NewGuid(),
            ClientId = "load-test-client",
            Changes = Enumerable.Range(0, 150).Select(i => new TaskChangeDto
            {
                OperationId = Guid.NewGuid(),
                OperationType = "Create",
                TaskId = Guid.NewGuid(),
                Actor = "LoadTester",
                Task = new TaskPayloadDto
                {
                    Title = $"Task {i}",
                    Status = "backlog",
                    Priority = "P2",
                    Owner = "tester",
                    ToolId = $"TOOL-{i}",
                    LotId = $"LOT-{i}",
                    CreatedAt = DateTime.UtcNow,
                    ShortRemark = "bulk",
                    Type = "Investigation",
                    Category = "MES",
                    Team = "MES",
                    Shift = "Day"
                }
            }).ToList()
        };

        var response = await service.PushTasksAsync(request, CancellationToken.None);

        Assert.Equal(150, response.Results.Count);
        Assert.All(response.Results, x => Assert.Equal(SyncOutcomes.Applied, x.Outcome));
    }
}
