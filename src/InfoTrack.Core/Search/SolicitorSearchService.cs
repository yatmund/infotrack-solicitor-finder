using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.Persistence;
using InfoTrack.Core.Reporting;
using InfoTrack.Core.Scraping;
using InfoTrack.Core.Solicitors;
using Microsoft.Extensions.Logging;

namespace InfoTrack.Core.Search;

/// <summary>
/// Default orchestration: scrape all locations (via the channel-based scraper), read the
/// previous baseline, persist the run, and build the insight report.
/// </summary>
public sealed partial class SolicitorSearchService(
    ILocationScraper scraper,
    ISolicitorRepository repository,
    IReportBuilder reportBuilder,
    TimeProvider timeProvider,
    ILogger<SolicitorSearchService> logger) : ISolicitorSearchService
{
    public async Task<SolicitorSearchResult> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var locations = Normalise(request.Locations);
        if (locations.Count == 0)
        {
            throw new ArgumentException("At least one location must be supplied.", nameof(request));
        }

        using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("solicitor-search");
        activity?.SetTag("search.location_count", locations.Count);
        if (logger.IsEnabled(LogLevel.Information))
        {
            var joined = string.Join(", ", locations);
            Log.SearchStarted(logger, locations.Count, joined);
        }

        var solicitors = await scraper.ScrapeAsync(locations, cancellationToken);
        activity?.SetTag("search.solicitor_count", solicitors.Count);

        // Upsert keeps one row per firm and tells us which firms are newly appearing leads.
        var now = timeProvider.GetUtcNow();
        var newSinceLastRun = await repository.UpsertAsync(solicitors, now, cancellationToken);

        var report = reportBuilder.Build(solicitors, newSinceLastRun, locations, now);
        Log.SearchCompleted(logger, solicitors.Count, report.NewSinceLastRun.Count);

        return new SolicitorSearchResult
        {
            Report = report,
            // One row per firm: a firm listed under several locations (or repeated on a page)
            // collapses to a single entry covering every location it serves.
            Solicitors = SolicitorDeduplicator.DistinctFirms(solicitors),
        };
    }

    public async Task<SolicitorSearchResult> GetCurrentReportAsync(CancellationToken cancellationToken = default)
    {
        var solicitors = await repository.GetAllAsync(cancellationToken);

        var locations = solicitors
            .Select(s => s.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(location => location, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // No diff on a plain read — newly-appearing firms are surfaced live via notifications.
        var report = reportBuilder.Build(solicitors, [], locations, timeProvider.GetUtcNow());

        return new SolicitorSearchResult
        {
            Report = report,
            Solicitors = SolicitorDeduplicator.DistinctFirms(solicitors),
        };
    }

    /// <summary>Trim, drop blanks, and de-duplicate locations case-insensitively, preserving order.</summary>
    private static List<string> Normalise(IReadOnlyList<string> locations)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();

        foreach (var raw in locations ?? [])
        {
            var trimmed = raw?.Trim();
            if (!string.IsNullOrEmpty(trimmed) && seen.Add(trimmed))
            {
                result.Add(trimmed);
            }
        }

        return result;
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information,
            Message = "Search started for {LocationCount} location(s): {Locations}")]
        public static partial void SearchStarted(ILogger logger, int locationCount, string locations);

        [LoggerMessage(Level = LogLevel.Information,
            Message = "Search completed: {SolicitorCount} solicitor(s), {NewCount} new since last run")]
        public static partial void SearchCompleted(ILogger logger, int solicitorCount, int newCount);
    }
}
