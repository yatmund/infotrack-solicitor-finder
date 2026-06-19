using InfoTrack.Api.Notifications;
using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.Notifications;
using InfoTrack.Core.Persistence;
using InfoTrack.Core.Reporting;
using InfoTrack.Core.Scraping;
using InfoTrack.Core.Search;
using InfoTrack.Core.SemanticSearch;
using InfoTrack.Core.Solicitors;
using Microsoft.Extensions.Options;

namespace InfoTrack.Api.Hosting;

/// <summary>
/// Seeds the database on startup, then re-scrapes the configured locations on a schedule
/// (<see cref="SeedingOptions.Interval"/>, default 15 min) to detect newly-appearing solicitors.
/// Each cycle scrapes → diffs against the previous run → persists → notifies on new firms →
/// backfills semantic embeddings (when enabled) → prunes old runs. Runs off the request path,
/// tolerates failure (errors are logged, not fatal), and skips the initial scrape when data exists.
/// </summary>
internal sealed partial class DatabaseSeeder(
    IServiceScopeFactory scopeFactory,
    IOptions<SeedingOptions> options,
    IOptions<SemanticSearchOptions> semanticOptions,
    IEnumerable<INewSolicitorNotifier> notifiers,
    SseNotificationBroadcaster broadcaster,
    ILogger<DatabaseSeeder> logger) : BackgroundService
{
    // Running counter so each injected demo firm gets a unique identity across cycles.
    private int _demoSequence;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            Log.Disabled(logger);
            return;
        }

        var locations = await ResolveLocationsAsync(settings.Scope, stoppingToken);

        // Initial cycle (may skip the scrape if data already exists), then a recurring monitor.
        await RunCycleAsync(locations, settings, isInitial: true, stoppingToken);

        if (settings.Interval <= TimeSpan.Zero)
        {
            return; // run-once mode
        }

        Log.Monitoring(logger, settings.Interval);
        using var timer = new PeriodicTimer(settings.Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunCycleAsync(locations, settings, isInitial: false, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is shutting down — nothing to do.
        }
    }

    private async Task RunCycleAsync(
        IReadOnlyList<string> locations,
        SeedingOptions settings,
        bool isInitial,
        CancellationToken stoppingToken)
    {
        try
        {
            using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("monitor-cycle");
            activity?.SetTag("cycle.initial", isInitial);
            activity?.SetTag("cycle.location_count", locations.Count);

            await using var scope = scopeFactory.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var repository = services.GetRequiredService<ISolicitorRepository>();

            var hadPriorData = await repository.HasAnyAsync(stoppingToken);

            // Cheap restarts: don't re-scrape on startup when data is already present.
            if (isInitial && settings.SkipIfDataExists && hadPriorData)
            {
                Log.Skipped(logger);
                return;
            }

            Log.Started(logger, locations.Count);
            var search = services.GetRequiredService<ISolicitorSearchService>();
            var result = await search.SearchAsync(new SearchRequest(locations), stoppingToken);
            Log.Completed(logger, result.Solicitors.Count);

            var timestamp = result.Report.GeneratedAt;
            var newFirms = new List<Solicitor>(result.Report.NewSinceLastRun);

            // Demo aid: inject synthetic new firms on recurring cycles so live notifications can be
            // shown without waiting for the directory itself to change.
            if (!isInitial && settings.DemoNewSolicitorsPerCycle > 0)
            {
                newFirms.AddRange(await InjectDemoNewSolicitorsAsync(
                    repository, settings.DemoNewSolicitorsPerCycle, timestamp, stoppingToken));
            }

            // Only notify once firms already existed (no storm on the first-ever seed, where
            // everything is "new").
            if (hadPriorData && newFirms.Count > 0)
            {
                await NotifyNewSolicitorsAsync(timestamp, newFirms, stoppingToken);
            }

            await IndexSemanticSearchAsync(services, stoppingToken);

            // Tell any connected dashboards the data changed so they re-fetch the report live.
            broadcaster.PublishReportUpdated(
                new ReportUpdatedEvent(timestamp, result.Report.TotalSolicitors + newFirms.Count - result.Report.NewSinceLastRun.Count));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is shutting down — nothing to do.
        }
        catch (Exception ex)
        {
            // A failed cycle must not kill the monitor loop.
            Log.Failed(logger, ex);
        }
    }

    /// <summary>
    /// Persists synthetic new firms (for demos) and returns the ones that were genuinely new, so
    /// they flow through the same notify/refresh path as real newly-appearing solicitors.
    /// </summary>
    private async Task<IReadOnlyList<Solicitor>> InjectDemoNewSolicitorsAsync(
        ISolicitorRepository repository,
        int count,
        DateTimeOffset timestamp,
        CancellationToken stoppingToken)
    {
        var firms = DemoSolicitorGenerator.Create(count, _demoSequence);
        _demoSequence += count;

        var inserted = await repository.UpsertAsync(firms, timestamp, stoppingToken);
        Log.DemoInjected(logger, inserted.Count);
        return inserted;
    }

    private async Task NotifyNewSolicitorsAsync(
        DateTimeOffset detectedAt,
        List<Solicitor> newSolicitors,
        CancellationToken stoppingToken)
    {
        var alert = new NewSolicitorAlert(detectedAt, newSolicitors);

        using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("notify");
        activity?.SetTag("notify.new_count", alert.NewSolicitors.Count);

        Log.NewSolicitors(logger, newSolicitors.Count);

        foreach (var notifier in notifiers)
        {
            try
            {
                await notifier.NotifyAsync(alert, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Log.NotifyFailed(logger, notifier.GetType().Name, ex);
            }
        }
    }

    private async Task IndexSemanticSearchAsync(IServiceProvider services, CancellationToken stoppingToken)
    {
        var settings = semanticOptions.Value;
        if (!settings.Enabled || !settings.IndexOnStartup)
        {
            return;
        }

        Log.IndexingStarted(logger);
        var indexer = services.GetRequiredService<ISemanticIndexer>();
        var result = await indexer.IndexPendingAsync(cancellationToken: stoppingToken);
        Log.IndexingFinished(logger, result.Embedded);
    }

    private async Task<IReadOnlyList<string>> ResolveLocationsAsync(
        SeedScope scope,
        CancellationToken cancellationToken)
    {
        if (scope != SeedScope.AllCities)
        {
            return DefaultLocations.All;
        }

        try
        {
            await using var serviceScope = scopeFactory.CreateAsyncScope();
            var catalog = serviceScope.ServiceProvider.GetRequiredService<ILocationCatalog>();
            var cities = await catalog.GetCitiesAsync(cancellationToken);
            if (cities.Count > 0)
            {
                return cities;
            }

            Log.CatalogEmpty(logger);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.CatalogFailed(logger, ex);
        }

        // Fall back to the known-good default list if discovery yields nothing or fails.
        return DefaultLocations.All;
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information, Message = "Startup seeding disabled; skipping.")]
        public static partial void Disabled(ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Startup seeding skipped; data already present.")]
        public static partial void Skipped(ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Seeding database from {LocationCount} location(s)…")]
        public static partial void Started(ILogger logger, int locationCount);

        [LoggerMessage(Level = LogLevel.Information, Message = "Seeding complete: {SolicitorCount} solicitor(s) stored.")]
        public static partial void Completed(ILogger logger, int solicitorCount);

        [LoggerMessage(Level = LogLevel.Information,
            Message = "Monitoring for new solicitors every {Interval}.")]
        public static partial void Monitoring(ILogger logger, TimeSpan interval);

        [LoggerMessage(Level = LogLevel.Information,
            Message = "Detected {Count} new solicitor(s); dispatching notifications.")]
        public static partial void NewSolicitors(ILogger logger, int count);

        [LoggerMessage(Level = LogLevel.Information,
            Message = "Injected {Count} synthetic demo solicitor(s).")]
        public static partial void DemoInjected(ILogger logger, int count);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Notifier {Notifier} failed.")]
        public static partial void NotifyFailed(ILogger logger, string notifier, Exception exception);

        [LoggerMessage(Level = LogLevel.Information, Message = "Backfilling semantic-search embeddings…")]
        public static partial void IndexingStarted(ILogger logger);

        [LoggerMessage(Level = LogLevel.Information,
            Message = "Semantic-search backfill complete: {Embedded} embedded.")]
        public static partial void IndexingFinished(ILogger logger, int embedded);

        [LoggerMessage(Level = LogLevel.Warning,
            Message = "Location catalogue returned no cities; falling back to default locations.")]
        public static partial void CatalogEmpty(ILogger logger);

        [LoggerMessage(Level = LogLevel.Warning,
            Message = "Location catalogue lookup failed; falling back to default locations.")]
        public static partial void CatalogFailed(ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Seeding cycle failed.")]
        public static partial void Failed(ILogger logger, Exception exception);
    }
}
