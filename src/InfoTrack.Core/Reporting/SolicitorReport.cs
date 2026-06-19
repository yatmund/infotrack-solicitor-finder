using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Reporting;

/// <summary>
/// A standardised, insight-oriented summary of a search run. This is the shape the
/// UI renders as its report.
/// </summary>
public sealed record SolicitorReport
{
    public required DateTimeOffset GeneratedAt { get; init; }

    /// <summary>Number of distinct locations searched.</summary>
    public required int LocationsSearched { get; init; }

    /// <summary>Total solicitor listings found across all locations.</summary>
    public required int TotalSolicitors { get; init; }

    /// <summary>Mean star rating across all rated listings, or null if none were rated.</summary>
    public required double? AverageRating { get; init; }

    /// <summary>Per-location breakdown, in the order the locations were requested.</summary>
    public required IReadOnlyList<LocationInsight> ByLocation { get; init; }

    /// <summary>Highest-rated firms nationally (tie-broken by review count).</summary>
    public required IReadOnlyList<RankedSolicitor> TopRated { get; init; }

    /// <summary>Most-reviewed firms nationally — a proxy for size / activity.</summary>
    public required IReadOnlyList<RankedSolicitor> MostReviewed { get; init; }

    /// <summary>Prevalence of each advertised accreditation across the result set.</summary>
    public required IReadOnlyList<QualityMarkStat> QualityMarks { get; init; }

    /// <summary>
    /// Firms present in this run that were absent from the previous run for the same
    /// location — i.e. newly appearing sales leads. Empty when there is no prior run.
    /// </summary>
    public required IReadOnlyList<Solicitor> NewSinceLastRun { get; init; }
}

/// <summary>Aggregated insight for a single searched location.</summary>
public sealed record LocationInsight
{
    public required string Location { get; init; }
    public required int Count { get; init; }
    public required double? AverageRating { get; init; }
    public required int TotalReviews { get; init; }
    public RankedSolicitor? TopRated { get; init; }
}

/// <summary>A solicitor positioned within a ranked league table.</summary>
public sealed record RankedSolicitor
{
    public required int Rank { get; init; }
    public required string Name { get; init; }
    public required string Location { get; init; }
    public required double? Rating { get; init; }
    public required int ReviewCount { get; init; }
}

/// <summary>Coverage of a single accreditation across the result set.</summary>
public sealed record QualityMarkStat
{
    public required string Mark { get; init; }
    public required int Count { get; init; }

    /// <summary>Share of all listings holding this mark, 0–100.</summary>
    public required double Percentage { get; init; }
}
