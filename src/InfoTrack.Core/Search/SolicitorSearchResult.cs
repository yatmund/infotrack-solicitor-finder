using InfoTrack.Core.Reporting;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Search;

/// <summary>
/// The outcome of a search: the standardised report plus the raw listings that back it.
/// </summary>
public sealed record SolicitorSearchResult
{
    /// <summary>Insight report derived from <see cref="Solicitors"/>.</summary>
    public required SolicitorReport Report { get; init; }

    /// <summary>Every solicitor found, in location-then-source order.</summary>
    public required IReadOnlyList<Solicitor> Solicitors { get; init; }
}
