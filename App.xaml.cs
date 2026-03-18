using MauiApp1.Services;
using Microsoft.Extensions.Logging;

namespace MauiApp1
{
    public partial class App : Application
    {
        private readonly AppStartupService _appStartupService;
        private readonly ISyncOrchestrator _syncOrchestrator;
        private readonly ILogger<App> _logger;
        private int _startupTriggered;

        public App(AppStartupService appStartupService, ISyncOrchestrator syncOrchestrator, ILogger<App> logger)
        {
            _appStartupService = appStartupService;
            _syncOrchestrator = syncOrchestrator;
            _logger = logger;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new MainPage()) { Title = "MauiApp1" };
            TriggerStartupInitialization();
            window.Resumed += (_, _) => _ = SafeTriggerResumeSyncAsync();
            return window;
        }

        private void TriggerStartupInitialization()
        {
            if (Interlocked.Exchange(ref _startupTriggered, 1) == 1)
            {
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await _appStartupService.InitializeAsync();
                }
                catch
                {
                    // AppStartupService already logs the failure; keep startup non-blocking for the shell.
                }
            });
        }

        private async Task SafeTriggerResumeSyncAsync()
        {
            try
            {
                await _syncOrchestrator.TriggerManualSyncAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Resume-triggered sync failed.");
            }
        }
    }
}
