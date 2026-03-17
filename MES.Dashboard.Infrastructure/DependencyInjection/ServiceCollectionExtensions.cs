using MES.Dashboard.Application.Interfaces.Repositories;
using MES.Dashboard.Application.Interfaces.Services;
using MES.Dashboard.Infrastructure.Oracle;
using MES.Dashboard.Infrastructure.Persistence;
using MES.Dashboard.Infrastructure.Persistence.Repositories;
using MES.Dashboard.Infrastructure.Sync;
using MES.Dashboard.Infrastructure.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Dashboard.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDashboardInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var syncOptions = new SyncFeatureOptions();
        configuration.GetSection("Sync").Bind(syncOptions);

        services.AddSingleton(syncOptions);
        services.AddSingleton<DatabaseService>();
        services.AddSingleton<ITaskRepository, TaskRepository>();
        services.AddSingleton<IOutboxService, OutboxService>();
        services.AddSingleton<IConflictInboxService, ConflictInboxService>();
        services.AddSingleton<IAttachmentSyncService, AttachmentSyncService>();
        services.AddSingleton<ISyncTelemetryService, SyncTelemetryService>();
        services.AddSingleton<SyncResilienceService>();
        services.AddSingleton<ISyncAccessTokenProvider, ClientCredentialsAccessTokenProvider>();
        services.AddSingleton<ISyncApiClient, SyncApiClient>();
        services.AddSingleton<ILotGenealogyApiClient, LotGenealogyApiClient>();
        services.AddSingleton<ISyncCursorService, SyncCursorService>();
        services.AddSingleton<ISyncQueueMetricsService, SyncQueueMetricsService>();
        services.AddSingleton<ISyncPushProcessor, SyncPushProcessor>();
        services.AddSingleton<ISyncPullProcessor, SyncPullProcessor>();

        var dataSource = configuration.GetConnectionString("MesOracleDb");
        var username = configuration.GetConnectionString("MesOracleUser");
        var password = configuration.GetConnectionString("MesOraclePassword");
        var connStr = $"User Id={username};Password={password};{dataSource}";

        services.AddSingleton<IMesRepository>(_ => new OracleMesRepository(connStr));
        services.AddSingleton<IToolQueryService, ToolQueryService>();
        services.AddSingleton<IWipQueryService, WipQueryService>();
        services.AddSingleton<ICeisLogQueryService, CeisLogQueryService>();
        services.AddSingleton<ICeisMsgLogQueryService, CeisMsgLogQueryService>();

        return services;
    }
}
