using MES.Dashboard.Application.Interfaces.Services;

namespace MES.Dashboard.Infrastructure.Tests;

internal sealed class TestAppDataPathProvider(string appDataDirectory) : IAppDataPathProvider
{
    public string AppDataDirectory { get; } = appDataDirectory;
}
