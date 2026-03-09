using MES.SyncApi.Data;
using MES.SyncApi.Options;
using MES.SyncApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MES.SyncApi.Tests;

internal static class TestSupport
{
    public static SyncDbContext CreateInMemoryDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<SyncDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var db = new SyncDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static IOptions<SyncApiOptions> CreateOptions(Action<SyncApiOptions>? configure = null)
    {
        var options = new SyncApiOptions();
        configure?.Invoke(options);
        return Microsoft.Extensions.Options.Options.Create(options);
    }

    public static ISyncApiTelemetryService CreateTelemetry() => new SyncApiTelemetryService();

    public static NullLogger<T> CreateLogger<T>() => NullLogger<T>.Instance;
}

internal sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Development";
    public string ApplicationName { get; set; } = "MES.SyncApi.Tests";
    public string ContentRootPath { get; set; } = contentRootPath;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
