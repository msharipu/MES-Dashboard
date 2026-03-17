using Asp.Versioning;
using MES.Dashboard.Application.Interfaces.Services;
using MES.SyncApi.Data;
using MES.SyncApi.Logging;
using MES.SyncApi.Options;
using MES.SyncApi.Services;
using MES.SyncApi.Services.Genealogy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var genealogyDebugLogPath = ResolveGenealogyDebugLogPath(builder.Environment);

builder.Services.Configure<SyncApiOptions>(builder.Configuration.GetSection(SyncApiOptions.SectionName));
builder.Services.Configure<JwtAuthOptions>(builder.Configuration.GetSection(JwtAuthOptions.SectionName));

builder.Logging.AddProvider(new GenealogyFileLoggerProvider(genealogyDebugLogPath, LogLevel.Debug));

builder.Services.AddDbContext<SyncDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SyncDb")));

var jwtAuthOptions = builder.Configuration.GetSection(JwtAuthOptions.SectionName).Get<JwtAuthOptions>() ?? new JwtAuthOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = jwtAuthOptions.RequireHttpsMetadata;

        if (!string.IsNullOrWhiteSpace(jwtAuthOptions.Authority))
        {
            options.Authority = jwtAuthOptions.Authority;
        }

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = !string.IsNullOrWhiteSpace(jwtAuthOptions.Audience),
            ValidAudience = string.IsNullOrWhiteSpace(jwtAuthOptions.Audience) ? null : jwtAuthOptions.Audience,
            ValidateIssuer = !string.IsNullOrWhiteSpace(jwtAuthOptions.Issuer),
            ValidIssuer = string.IsNullOrWhiteSpace(jwtAuthOptions.Issuer) ? null : jwtAuthOptions.Issuer,
            ValidateIssuerSigningKey = !string.IsNullOrWhiteSpace(jwtAuthOptions.SigningKey),
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwtAuthOptions.SigningKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtAuthOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("SyncAccess", policy =>
    {
        policy.RequireAuthenticatedUser();

        if (!string.IsNullOrWhiteSpace(jwtAuthOptions.RequiredScope))
        {
            policy.RequireAssertion(context =>
            {
                var scopeValues = context.User.FindAll("scope")
                    .Concat(context.User.FindAll("scp"))
                    .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));

                return scopeValues.Contains(jwtAuthOptions.RequiredScope, StringComparer.OrdinalIgnoreCase);
            });
        }
    });

builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

builder.Services.AddSingleton<ISyncApiTelemetryService, SyncApiTelemetryService>();
builder.Services.AddScoped<ISyncPushService, SyncPushService>();
builder.Services.AddScoped<ISyncPullService, SyncPullService>();
builder.Services.AddScoped<IAttachmentTransferService, AttachmentTransferService>();
builder.Services.AddSingleton<IGenealogyOracleRepository>(_ =>
    new GenealogyOracleRepository(ResolveMesOracleConnectionString(builder.Configuration)));
builder.Services.AddScoped<IGenealogyInputResolutionService, GenealogyInputResolutionService>();
builder.Services.AddScoped<IGenealogyTraversalService, GenealogyTraversalService>();
builder.Services.AddScoped<IGenealogyEnrichmentService, GenealogyEnrichmentService>();
builder.Services.AddScoped<IGenealogyExportService, GenealogyExportService>();
builder.Services.AddScoped<IGenealogyQueryService, GenealogyQueryService>();

var app = builder.Build();

AppendGenealogyDebugSessionHeader(genealogyDebugLogPath);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SyncDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

static string ResolveGenealogyDebugLogPath(IHostEnvironment environment)
{
    return Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "docs", "DEBUG_LOGS_GENEOLOGY.txt"));
}

static void AppendGenealogyDebugSessionHeader(string filePath)
{
    Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
    File.AppendAllLines(
        filePath,
        [
            string.Empty,
            $"===== Genealogy debug session started {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} ====="
        ]);
}

static string ResolveMesOracleConnectionString(IConfiguration configuration)
{
    var directConnectionString = configuration.GetConnectionString("MesOracleDb");
    if (!string.IsNullOrWhiteSpace(directConnectionString))
    {
        return directConnectionString;
    }

    var dataSource = configuration["ConnectionStrings:MesOracleDataSource"];
    var username = configuration["ConnectionStrings:MesOracleUser"];
    var password = configuration["ConnectionStrings:MesOraclePassword"];

    if (string.IsNullOrWhiteSpace(dataSource))
    {
        return string.Empty;
    }

    if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
    {
        return $"User Id={username};Password={password};{dataSource}";
    }

    return dataSource;
}
