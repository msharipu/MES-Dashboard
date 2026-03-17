using Microsoft.Extensions.Logging;

namespace MES.SyncApi.Logging;

internal sealed class GenealogyFileLogger(
    string categoryName,
    string filePath,
    LogLevel minimumLevel,
    object syncRoot) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel >= minimumLevel && IsGenealogyCategory(categoryName);
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = formatter(state, exception);
        var lines = new List<string>
        {
            $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{logLevel}] {categoryName}: {message}"
        };

        if (exception is not null)
        {
            lines.Add(exception.ToString());
        }

        lock (syncRoot)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.AppendAllLines(filePath, lines);
        }
    }

    private static bool IsGenealogyCategory(string categoryName)
    {
        return categoryName.StartsWith("MES.SyncApi.Services.Genealogy", StringComparison.Ordinal)
            || string.Equals(categoryName, "MES.SyncApi.Controllers.LotGenealogyController", StringComparison.Ordinal);
    }
}
