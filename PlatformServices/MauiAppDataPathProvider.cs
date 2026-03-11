using MES.Dashboard.Application.Interfaces.Services;

namespace MauiApp1.PlatformServices;

public sealed class MauiAppDataPathProvider : IAppDataPathProvider
{
    public string AppDataDirectory => FileSystem.AppDataDirectory;
}
