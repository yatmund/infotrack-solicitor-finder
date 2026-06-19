namespace InfoTrack.Core.Scraping;

/// <summary>
/// Discovers the set of locations the source directory advertises, so searches can cover
/// every available city rather than only a hard-coded list.
/// </summary>
public interface ILocationCatalog
{
    /// <summary>Returns the cities the directory lists, de-duplicated and ordered by name.</summary>
    Task<IReadOnlyList<string>> GetCitiesAsync(CancellationToken cancellationToken = default);
}
