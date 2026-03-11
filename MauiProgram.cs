using MemoryToolkit.Maui;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Logging;
using MES.Dashboard.Infrastructure.DependencyInjection;
using MES.Dashboard.Infrastructure.Persistence;
using MauiApp1.PlatformServices;
using MauiApp1.Services;

namespace MauiApp1
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            var config = new ConfigurationBuilder()
                        .SetBasePath(AppContext.BaseDirectory)
                        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                        .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
                        .AddEnvironmentVariables()
                        .Build();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Configuration.AddConfiguration(config);

            var configJson = builder.Configuration;
            string dataSource = configJson.GetConnectionString("MesOracleDb");
            string username = configJson.GetConnectionString("MesOracleUser");
            string password = configJson.GetConnectionString("MesOraclePassword");

            string connStr = $"User Id={username};Password={password};{dataSource}";

            builder.Services.AddSingleton<IMesRepository>(sp => new OracleMesRepository(connStr));

            builder.Services.AddSingleton<WipService>();
            builder.Services.AddSingleton<ToolService>();
            builder.Services.AddSingleton<CeisLogService>();
            builder.Services.AddSingleton<CeisMsgLogService>();
            builder.Services.AddSingleton<IAttachmentPickerService, AttachmentPickerService>();
            builder.Services.AddSingleton<IAppDataPathProvider, MauiAppDataPathProvider>();
            builder.Services.AddDashboardInfrastructure(builder.Configuration);
            builder.Services.AddSingleton<TaskActivityService>();
            builder.Services.AddSingleton<TaskService>();
            builder.Services.AddSingleton<ISyncOrchestrator, SyncOrchestrator>();

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();

            builder.UseLeakDetection(collectionTarget =>
            {
                Application.Current?.Windows[0].Page.DisplayAlert("Leak Detected",
                    $"{collectionTarget.Name} is a zombie!", "OK");
            });
#endif

            //var app = builder.Build();
            //app.Services.GetRequiredService<DatabaseService>().InitializeAsync().GetAwaiter().GetResult();
            //return app;
            return builder.Build();
        }
    }
}
