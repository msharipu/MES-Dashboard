using MES.Dashboard.Application.Tasks.Contracts;

namespace MES.Dashboard.Application.Interfaces.Services;

public interface IConflictInboxService
{
    Task<IReadOnlyList<ConflictInboxEntry>> GetOpenConflictsAsync();
    Task StoreConflictAsync(ConflictInboxEntry conflict);
    Task ResolveKeepMineAsync(Guid conflictId);
    Task ResolveAcceptServerAsync(Guid conflictId);
}
