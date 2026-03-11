using MES.Dashboard.Application.Tasks.Contracts;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Repositories;
using DomainTask = MES.Dashboard.Domain.Tasks.Task;
using DomainTaskAttachment = MES.Dashboard.Domain.Tasks.TaskAttachment;

namespace MES.Dashboard.Infrastructure.Tests;

public sealed class TaskRepositoryTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "mes-dashboard-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task CreateTaskAsync_PersistsTaskAttachmentsAndOutbox()
    {
        Directory.CreateDirectory(_tempRoot);
        var database = new DatabaseService(new TestAppDataPathProvider(_tempRoot));
        var sut = new TaskRepository(database);

        var taskId = Guid.NewGuid();
        var task = new DomainTask
        {
            TaskId = taskId,
            Title = "Disposition lot",
            Owner = "MES Eng",
            CreatedAt = DateTime.UtcNow,
            Attachments =
            [
                new DomainTaskAttachment
                {
                    AttachmentId = Guid.NewGuid(),
                    TaskId = taskId,
                    FileName = "screenshot.png",
                    StoragePath = Path.Combine(_tempRoot, "screenshot.png"),
                    MimeType = "image/png",
                    SizeBytes = 128,
                    CreatedAt = DateTime.UtcNow
                }
            ]
        };

        var outbox = new OutboxEntry
        {
            OutboxId = Guid.NewGuid(),
            EntityType = "Task",
            EntityId = taskId,
            OperationType = "Create",
            PayloadJson = "{}",
            CreatedAt = DateTime.UtcNow
        };

        await sut.CreateTaskAsync(task, outbox);
        var conn = await database.GetConnectionAsync();
        var persisted = await sut.GetTaskByIdAsync(taskId);

        Assert.NotNull(persisted);
        Assert.Single(persisted!.Attachments);

        var outboxCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Outbox WHERE EntityId = ?", taskId);
        Assert.Equal(1, outboxCount);
    }

    [Fact]
    public async Task DeleteTaskAsync_RemovesTaskAndCreatesTombstone()
    {
        Directory.CreateDirectory(_tempRoot);
        var database = new DatabaseService(new TestAppDataPathProvider(_tempRoot));
        var sut = new TaskRepository(database);

        var taskId = Guid.NewGuid();
        var filePath = Path.Combine(_tempRoot, "delete-me.txt");
        await File.WriteAllTextAsync(filePath, "artifact");

        await sut.CreateTaskAsync(new DomainTask
        {
            TaskId = taskId,
            Title = "Delete me",
            CreatedAt = DateTime.UtcNow,
            Attachments =
            [
                new DomainTaskAttachment
                {
                    AttachmentId = Guid.NewGuid(),
                    TaskId = taskId,
                    FileName = "delete-me.txt",
                    StoragePath = filePath,
                    MimeType = "text/plain",
                    SizeBytes = 8,
                    CreatedAt = DateTime.UtcNow
                }
            ]
        });

        await sut.DeleteTaskAsync(taskId);

        var conn = await database.GetConnectionAsync();
        var taskCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Tasks WHERE TaskId = ?", taskId);
        var tombstoneCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Tombstones WHERE EntityType = 'Task' AND EntityId = ?", taskId);

        Assert.Equal(0, taskCount);
        Assert.Equal(1, tombstoneCount);
        Assert.False(File.Exists(filePath));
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
