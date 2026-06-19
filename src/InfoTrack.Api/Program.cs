using InfoTrack.Api.Diagnostics;
using InfoTrack.Api.Endpoints;
using InfoTrack.Api.Hosting;
using InfoTrack.Api.Notifications;
using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.DependencyInjection;
using InfoTrack.Core.Notifications;
using InfoTrack.Core.Scraping;
using InfoTrack.Infrastructure.DependencyInjection;
using InfoTrack.Infrastructure.Persistence;
using InfoTrack.Infrastructure.Scraping;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Instrumentation.AspNetCore;
using OpenTelemetry.Trace;
using Pgvector.EntityFrameworkCore;
using Pgvector.Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: OpenTelemetry, health checks, resilient HTTP, service discovery.
builder.AddServiceDefaults();

// Export our own scrape/parse/search spans alongside the framework instrumentation.
builder.Services.ConfigureOpenTelemetryTracerProvider(tracing =>
    tracing.AddSource(InfoTrackDiagnostics.ActivitySourceName));

// Keep request traces useful: drop health probes and the long-lived SSE stream (whose span would
// otherwise stay open for the connection's lifetime). Replaces the ServiceDefaults filter.
builder.Services.Configure<AspNetCoreTraceInstrumentationOptions>(options =>
    options.Filter = context =>
        !context.Request.Path.StartsWithSegments("/health")
        && !context.Request.Path.StartsWithSegments("/alive")
        && !context.Request.Path.StartsWithSegments("/api/notifications/stream"));

// PostgreSQL via the Aspire client integration ("solicitors" matches the AppHost resource).
// AddNpgsqlDbContext can't customise the data source builder, but pgvector's type mapping must
// live on the data source — so we register a vector-aware NpgsqlDataSource, pool the DbContext
// over it (with EF-level vector translation), then enrich for Aspire health checks/telemetry.
builder.AddNpgsqlDataSource(
    "solicitors",
    configureDataSourceBuilder: dataSourceBuilder => dataSourceBuilder.UseVector());

builder.Services.AddDbContextPool<SolicitorDbContext>((serviceProvider, options) =>
    options.UseNpgsql(
        serviceProvider.GetRequiredService<NpgsqlDataSource>(),
        npgsql => npgsql.UseVector()));

builder.EnrichNpgsqlDbContext<SolicitorDbContext>();

// Domain + infrastructure services.
builder.Services.AddSolicitorCore();
builder.Services.AddInfrastructure();
builder.Services.AddSemanticSearch(builder.Configuration);
builder.Services.Configure<SolicitorsComOptions>(
    builder.Configuration.GetSection(SolicitorsComOptions.SectionName));
builder.Services.Configure<ScrapeOptions>(
    builder.Configuration.GetSection(ScrapeOptions.SectionName));

// New-solicitor notifications: in-app SSE stream + outbound webhook (Slack/Discord/generic).
builder.Services.AddSingleton<SseNotificationBroadcaster>();
builder.Services.AddSingleton<INewSolicitorNotifier>(
    serviceProvider => serviceProvider.GetRequiredService<SseNotificationBroadcaster>());
builder.Services.AddWebhookNotifications(builder.Configuration);

// Background service that seeds the database on startup and then re-scrapes on a schedule,
// notifying when newly-appearing solicitors are detected.
builder.Services.Configure<SeedingOptions>(
    builder.Configuration.GetSection(SeedingOptions.SectionName));
builder.Services.AddHostedService<DatabaseSeeder>();

// RFC 9457 ProblemDetails for all error responses, via a single boundary handler.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// CORS for the SPA. Origins are configurable; in development any origin is allowed.
const string spaCorsPolicy = "spa";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(spaCorsPolicy, policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins);
    }
    else
    {
        policy.SetIsOriginAllowed(_ => true);
    }

    policy.AllowAnyHeader().AllowAnyMethod();
}));

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(spaCorsPolicy);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();
app.MapSolicitorEndpoints();
app.MapSemanticSearchEndpoints();
app.MapNotificationEndpoints();

await InitializeDatabaseAsync(app);

await app.RunAsync();

return;

// Ensures the schema exists on startup so the app runs with no manual DB setup.
// Uses EnsureCreated (no migration tooling required); swap to Database.MigrateAsync()
// once migrations are generated via dotnet-ef.
static async Task InitializeDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SolicitorDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

/// <summary>Exposed so the integration test host (WebApplicationFactory) can reference the entry point.</summary>
public partial class Program;
