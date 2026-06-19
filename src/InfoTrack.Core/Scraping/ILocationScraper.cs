using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Scraping;

/// <summary>
/// Scrapes a set of locations, fetching and parsing each. Implementations bound concurrency
/// and tolerate per-location failures.
/// </summary>
public interface ILocationScraper
{
    /// <summary>
    /// Fetches and parses every location, returning the combined set of solicitors found.
    /// </summary>
    Task<IReadOnlyList<Solicitor>> ScrapeAsync(
        IReadOnlyList<string> locations,
        CancellationToken cancellationToken = default);
}
