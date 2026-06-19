namespace InfoTrack.Core.Search;

/// <summary>
/// Orchestrates a conveyancing search: scrape each location, persist the run,
/// and produce an insight report.
/// </summary>
public interface ISolicitorSearchService
{
    Task<SolicitorSearchResult> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default);
}
