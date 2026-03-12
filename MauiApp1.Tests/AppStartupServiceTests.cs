using Microsoft.Extensions.Logging.Abstractions;
using MauiApp1.Services;

namespace MauiApp1.Tests;

public sealed class AppStartupServiceTests
{
    [Fact]
    public async Task InitializeAsync_RunsLocalInitAndSyncOnlyOnce_WhenCalledConcurrently()
    {
        var localInit = new CountingLocalInitializationService();
        var syncBootstrap = new CountingSyncBootstrapService();
        var startupState = new StartupStateService();
        var sut = new AppStartupService(localInit, syncBootstrap, startupState, NullLogger<AppStartupService>.Instance);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => sut.InitializeAsync()));

        Assert.Equal(1, localInit.CallCount);
        Assert.Equal(1, syncBootstrap.CallCount);
        Assert.True(startupState.IsInitialized);
        Assert.True(startupState.SyncStarted);
        Assert.Null(startupState.InitializationError);
    }

    [Fact]
    public async Task InitializeAsync_StartsSyncOnlyAfterLocalInitializationCompletes()
    {
        var localInit = new SequencedLocalInitializationService();
        var syncBootstrap = new SequencedSyncBootstrapService(localInit);
        var startupState = new StartupStateService();
        var sut = new AppStartupService(localInit, syncBootstrap, startupState, NullLogger<AppStartupService>.Instance);

        await sut.InitializeAsync();

        Assert.True(localInit.InitializationCompleted);
        Assert.True(syncBootstrap.StartedAfterLocalInit);
        Assert.True(startupState.IsInitialized);
    }

    [Fact]
    public async Task InitializeAsync_DoesNotThrow_WhenSyncBootstrapFailsAfterLocalInitialization()
    {
        var localInit = new CountingLocalInitializationService();
        var syncBootstrap = new FailingSyncBootstrapService();
        var startupState = new StartupStateService();
        var sut = new AppStartupService(localInit, syncBootstrap, startupState, NullLogger<AppStartupService>.Instance);

        await sut.InitializeAsync();

        Assert.Equal(1, localInit.CallCount);
        Assert.Equal(1, syncBootstrap.CallCount);
        Assert.False(startupState.SyncStarted);
        Assert.False(startupState.IsInitializing);
        Assert.Contains("sync bootstrap failed", startupState.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class CountingLocalInitializationService : ILocalInitializationService
    {
        public int CallCount { get; private set; }

        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class CountingSyncBootstrapService : ISyncBootstrapService
    {
        public int CallCount { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class SequencedLocalInitializationService : ILocalInitializationService
    {
        public bool InitializationCompleted { get; private set; }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await Task.Delay(25, cancellationToken);
            InitializationCompleted = true;
        }
    }

    private sealed class SequencedSyncBootstrapService(SequencedLocalInitializationService localInitializationService) : ISyncBootstrapService
    {
        public bool StartedAfterLocalInit { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            StartedAfterLocalInit = localInitializationService.InitializationCompleted;
            return Task.CompletedTask;
        }
    }

    private sealed class FailingSyncBootstrapService : ISyncBootstrapService
    {
        public int CallCount { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            throw new InvalidOperationException("Sync bootstrap failed.");
        }
    }
}
