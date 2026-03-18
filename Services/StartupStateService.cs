namespace MauiApp1.Services;

public sealed class StartupStateService
{
    public bool IsInitializing { get; private set; }
    public bool IsInitialized { get; private set; }
    public bool SyncStarted { get; private set; }
    public string? InitializationError { get; private set; }
    public string StatusMessage { get; private set; } = "Startup not started.";

    public event Action? Changed;

    public void MarkInitializing(string statusMessage)
    {
        IsInitializing = true;
        IsInitialized = false;
        InitializationError = null;
        StatusMessage = statusMessage;
        NotifyChanged();
    }

    public void MarkLocalInitializationComplete()
    {
        IsInitializing = true;
        StatusMessage = "Local data is ready. Starting sync services...";
        NotifyChanged();
    }

    public void MarkSyncStarted()
    {
        IsInitializing = false;
        IsInitialized = true;
        SyncStarted = true;
        InitializationError = null;
        StatusMessage = "Startup complete.";
        NotifyChanged();
    }

    public void MarkFailed(string statusMessage)
    {
        IsInitializing = false;
        IsInitialized = false;
        InitializationError = statusMessage;
        StatusMessage = statusMessage;
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        if (Changed is null)
        {
            return;
        }

        if (MainThread.IsMainThread)
        {
            Changed.Invoke();
            return;
        }

        MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke());
    }
}
