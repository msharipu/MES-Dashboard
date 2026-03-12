namespace MauiApp1.Services;

public interface ILocalInitializationService
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
