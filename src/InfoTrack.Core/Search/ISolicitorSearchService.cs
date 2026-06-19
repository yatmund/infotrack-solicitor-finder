namespace InfoTrack.Core.Search;

/// <summary>
/// Orchestrates a conveyancing search: scrape each location, persist the run,
/// and produce an insight report.
/// </summary>
public interface ISolicitorSearchService
{
    Task<SolicitorSearchResult> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds an insight report from the already-persisted data, without scraping. Used to render
    /// the dashboard on page load and to refresh it after the background monitor updates the data.
    /// </summary>
    Task<SolicitorSearchResult> GetCurrentReportAsync(CancellationToken cancellationToken = default);
}
