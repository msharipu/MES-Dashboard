using MemoryToolkit.Maui;
using Microsoft.Extensions.Configuration;
//using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Logging;
using static MauiApp1.Components.Pages.TaskBoard;


namespace MauiApp1
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            //.SetBasePath(FileSystem.AppDataDirectory)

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

            // Register service with conn string from config
            //string dataSource = config.GetConnectionString("MesOracleDb");
            //string username = Environment.GetEnvironmentVariable("MES_ORACLE_USER");
            //string password = Environment.GetEnvironmentVariable("MES_ORACLE_PASS");

            //string connStr = $"User Id={username};Password={password};{dataSource}";
            var configJson = builder.Configuration;
            string dataSource = configJson.GetConnectionString("MesOracleDb");
            string username = configJson.GetConnectionString("MesOracleUser");
            string password = configJson.GetConnectionString("MesOraclePassword");

            string connStr = $"User Id={username};Password={password};{dataSource}";

            //#if DEBUG
            //            builder.Services.AddSingleton<IMesRepository, MockMesRepository>();
            //#else
            builder.Services.AddSingleton<IMesRepository>(sp => new OracleMesRepository(connStr));
            //#endif

            builder.Services.AddSingleton<WipService>();
            builder.Services.AddSingleton<ToolService>();
            builder.Services.AddSingleton<CeisLogService>();
            builder.Services.AddSingleton<CeisMsgLogService>();
            //builder.Services.AddSingleton<IImageAttachmentService, ImageAttachmentService>();
            builder.Services.AddSingleton<IAttachmentPickerService, AttachmentPickerService>();


            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();

            // Ensure UseLeakDetection is called after logging has been configured!
            builder.UseLeakDetection(collectionTarget =>
            {
                // This callback will run any time a leak is detected.
                Application.Current?.Windows[0].Page.DisplayAlert("💦Leak Detected💦",
                    $"❗🧟❗{collectionTarget.Name} is a zombie!", "OK");
            });
#endif

            return builder.Build();
        }
    }
}
