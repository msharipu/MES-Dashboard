namespace MauiApp1.Services;

public interface ISyncBootstrapService
{
    Task StartAsync(CancellationToken cancellationToken = default);
}
