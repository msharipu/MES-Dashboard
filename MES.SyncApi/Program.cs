using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using MES.SyncApi.Auth;
using MES.SyncApi.Data;
using MES.SyncApi.Options;
using MES.SyncApi.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ApiKeyAuthOptions>(builder.Configuration.GetSection(ApiKeyAuthOptions.SectionName));
builder.Services.Configure<SyncApiOptions>(builder.Configuration.GetSection(SyncApiOptions.SectionName));

builder.Services.AddDbContext<SyncDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SyncDb")));

builder.Services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SyncPush", policy =>
    {
        policy.AddAuthenticationSchemes(ApiKeyAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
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

var app = builder.Build();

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
