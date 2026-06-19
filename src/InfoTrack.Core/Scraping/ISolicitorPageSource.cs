namespace InfoTrack.Core.Scraping;

/// <summary>
/// Retrieves the raw conveyancing results HTML for a given location.
/// This isolates all network I/O from parsing so the parser can be unit-tested
/// against static fixtures.
/// </summary>
public interface ISolicitorPageSource
{
    /// <summary>
    /// Fetches the results page markup for <paramref name="location"/>.
    /// </summary>
    /// <returns>The raw HTML of the results page.</returns>
    Task<string> FetchResultsHtmlAsync(string location, CancellationToken cancellationToken = default);
}
