using MauiApp1.Models;

namespace MauiApp1.Services;

public interface IConflictInboxService
{
    Task<IReadOnlyList<ConflictInboxItem>> GetOpenConflictsAsync();
    Task StoreConflictAsync(ConflictInboxItem conflict);
    Task ResolveKeepMineAsync(Guid conflictId);
    Task ResolveAcceptServerAsync(Guid conflictId);
}
