using MauiApp1.Services;

namespace MauiApp1
{
    public partial class App : Application
    {
        private readonly AppStartupService _appStartupService;
        private readonly ISyncOrchestrator _syncOrchestrator;
        private int _startupTriggered;

        public App(AppStartupService appStartupService, ISyncOrchestrator syncOrchestrator)
        {
            _appStartupService = appStartupService;
            _syncOrchestrator = syncOrchestrator;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new MainPage()) { Title = "MauiApp1" };
            TriggerStartupInitialization();
            window.Resumed += (_, _) => _ = _syncOrchestrator.TriggerManualSyncAsync();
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
    }
}
