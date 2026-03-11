using System.Text.Json;
using MES.Dashboard.Application.Sync.Contracts;
using MES.Dashboard.Application.Tasks.Contracts;

namespace MES.Dashboard.Application.Tests;

public sealed class SyncContractTests
{
    [Fact]
    public void ClientSyncPushRequest_HasSafeDefaults()
    {
        var request = new ClientSyncPushRequestDto();

        Assert.Equal(Guid.Empty, request.BatchId);
        Assert.Equal(string.Empty, request.ClientId);
        Assert.NotNull(request.Changes);
        Assert.Empty(request.Changes);
    }

    [Fact]
    public void ConflictInboxEntry_PreservesPayloadThroughSerialization()
    {
        var entry = new ConflictInboxEntry
        {
            ConflictId = Guid.NewGuid(),
            TaskId = Guid.NewGuid(),
            OutboxId = Guid.NewGuid(),
            Status = "Open",
            OperationType = "Update",
            Message = "Server and client changed owner",
            ConflictFieldsJson = "[\"Owner\"]",
            LocalPayloadJson = "{\"owner\":\"MES Eng\"}",
            ServerPayloadJson = "{\"owner\":\"Shift Lead\"}",
            ServerRowVersion = "rv-1",
            Actor = "MES Eng",
            CreatedAt = DateTime.UtcNow
        };

        var json = JsonSerializer.Serialize(entry);
        var clone = JsonSerializer.Deserialize<ConflictInboxEntry>(json);

        Assert.NotNull(clone);
        Assert.Equal(entry.ConflictId, clone!.ConflictId);
        Assert.Equal(entry.TaskId, clone.TaskId);
        Assert.Equal(entry.ConflictFieldsJson, clone.ConflictFieldsJson);
        Assert.Equal(entry.LocalPayloadJson, clone.LocalPayloadJson);
        Assert.Equal(entry.ServerPayloadJson, clone.ServerPayloadJson);
    }
}
