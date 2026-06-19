using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Reporting;

/// <summary>
/// Turns a flat set of scraped solicitors into a standardised insight report.
/// </summary>
public interface IReportBuilder
{
    /// <summary>
    /// Builds the report for a search.
    /// </summary>
    /// <param name="current">Solicitors found in this search.</param>
    /// <param name="newSinceLastRun">
    /// Firms newly discovered by this search (from the upsert). Pass an empty collection when none.
    /// </param>
    /// <param name="locations">Locations searched, in request order.</param>
    /// <param name="generatedAt">Timestamp to stamp on the report.</param>
    SolicitorReport Build(
        IReadOnlyList<Solicitor> current,
        IReadOnlyList<Solicitor> newSinceLastRun,
        IReadOnlyList<string> locations,
        DateTimeOffset generatedAt);
}
