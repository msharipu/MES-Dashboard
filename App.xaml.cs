using MauiApp1.Services;

namespace MauiApp1
{
    public partial class App : Application
    {
        private readonly ISyncOrchestrator _syncOrchestrator;

        public App(ISyncOrchestrator syncOrchestrator)
        {
            _syncOrchestrator = syncOrchestrator;
            InitializeComponent();

            _ = _syncOrchestrator.StartAsync();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new MainPage()) { Title = "MauiApp1" };
            window.Resumed += (_, _) => _ = _syncOrchestrator.TriggerManualSyncAsync();
            return window;
        }
    }
}
