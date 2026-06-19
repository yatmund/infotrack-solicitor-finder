using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Persistence;

/// <summary>
/// Stores solicitor firms, kept current via upsert so each firm appears exactly once
/// (keyed by location + name).
/// </summary>
public interface ISolicitorRepository
{
    /// <summary>
    /// Upserts the scraped firms: inserts firms not seen before, updates existing ones in place.
    /// Returns the firms that were newly inserted by this call — the new leads. An existing firm
    /// whose embedded document changed has its embedding cleared so it is re-indexed.
    /// </summary>
    /// <param name="scraped">Firms from the current scrape.</param>
    /// <param name="timestamp">Time to record as first/last-seen.</param>
    Task<IReadOnlyList<Solicitor>> UpsertAsync(
        IReadOnlyList<Solicitor> scraped,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default);

    /// <summary>Whether any firms are stored yet (used to suppress the first-seed notification storm).</summary>
    Task<bool> HasAnyAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads every stored firm (one row per location + name), for building a report from the
    /// already-persisted data without scraping.
    /// </summary>
    Task<IReadOnlyList<Solicitor>> GetAllAsync(CancellationToken cancellationToken = default);
}
