using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Scraping;

/// <summary>
/// Parses a conveyancing results page into structured <see cref="Solicitor"/> records.
/// Implementations are pure (no I/O) and deterministic for a given input.
/// </summary>
public interface ISolicitorHtmlParser
{
    /// <summary>
    /// Extracts every solicitor listing from <paramref name="html"/>.
    /// </summary>
    /// <param name="html">Raw results-page markup.</param>
    /// <param name="location">The location the page was requested for; stamped onto each result.</param>
    IReadOnlyList<Solicitor> Parse(string html, string location);
}
