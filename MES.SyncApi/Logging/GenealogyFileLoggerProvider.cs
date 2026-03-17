using Microsoft.Extensions.Logging;

namespace MES.SyncApi.Logging;

internal sealed class GenealogyFileLoggerProvider(
    string filePath,
    LogLevel minimumLevel) : ILoggerProvider
{
    private readonly object syncRoot = new();

    public ILogger CreateLogger(string categoryName)
    {
        return new GenealogyFileLogger(categoryName, filePath, minimumLevel, syncRoot);
    }

    public void Dispose()
    {
    }
}
