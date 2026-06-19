using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Reporting;

/// <summary>
/// Default <see cref="IReportBuilder"/>. Pure and deterministic: the same inputs
/// always yield the same report, which makes it trivial to unit-test.
/// </summary>
public sealed class ReportBuilder : IReportBuilder
{
    /// <summary>How many firms to include in each national league table.</summary>
    public const int LeagueTableSize = 10;

    public SolicitorReport Build(
        IReadOnlyList<Solicitor> current,
        IReadOnlyList<Solicitor> newSinceLastRun,
        IReadOnlyList<string> locations,
        DateTimeOffset generatedAt)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(newSinceLastRun);
        ArgumentNullException.ThrowIfNull(locations);

        // National headline figures and league tables count each firm once, even when it is
        // listed under several locations. Per-location insights stay per-location (deduped
        // within each location) so a multi-branch firm still shows up in every city it serves.
        var firms = SolicitorDeduplicator.DistinctFirms(current);

        return new SolicitorReport
        {
            GeneratedAt = generatedAt,
            LocationsSearched = locations.Count,
            TotalSolicitors = firms.Count,
            AverageRating = AverageRating(firms),
            ByLocation = BuildLocationInsights(current, locations),
            TopRated = RankByRating(firms),
            MostReviewed = RankByReviews(firms),
            QualityMarks = BuildQualityMarkStats(firms),
            NewSinceLastRun = newSinceLastRun,
        };
    }

    private static double? AverageRating(IReadOnlyList<Solicitor> solicitors)
    {
        var stars = solicitors
            .Where(s => s.Rating is not null)
            .Select(s => s.Rating!.Value.Stars)
            .ToList();

        return stars.Count == 0 ? null : Math.Round(stars.Average(), 2);
    }

    private static List<LocationInsight> BuildLocationInsights(
        IReadOnlyList<Solicitor> current,
        IReadOnlyList<string> locations)
    {
        var insights = new List<LocationInsight>(locations.Count);

        foreach (var location in locations)
        {
            var inLocation = SolicitorDeduplicator.DistinctFirms(current
                .Where(s => string.Equals(s.Location, location, StringComparison.OrdinalIgnoreCase))
                .ToList());

            var ranked = RankByRating(inLocation, take: 1);
            var topRated = ranked.Count > 0 ? ranked[0] : null;

            insights.Add(new LocationInsight
            {
                Location = location,
                Count = inLocation.Count,
                AverageRating = AverageRating(inLocation),
                TotalReviews = inLocation.Sum(s => s.Rating?.ReviewCount ?? 0),
                TopRated = topRated,
            });
        }

        return insights;
    }

    private static List<RankedSolicitor> RankByRating(
        IReadOnlyList<Solicitor> solicitors,
        int take = LeagueTableSize) =>
        Rank(
            solicitors
                .Where(s => s.Rating is not null)
                .OrderByDescending(s => s.Rating!.Value.Stars)
                .ThenByDescending(s => s.Rating!.Value.ReviewCount),
            take);

    private static List<RankedSolicitor> RankByReviews(
        IReadOnlyList<Solicitor> solicitors,
        int take = LeagueTableSize) =>
        Rank(
            solicitors
                .Where(s => s.Rating is { ReviewCount: > 0 })
                .OrderByDescending(s => s.Rating!.Value.ReviewCount)
                .ThenByDescending(s => s.Rating!.Value.Stars),
            take);

    private static List<RankedSolicitor> Rank(IEnumerable<Solicitor> ordered, int take) =>
        ordered
            .Take(take)
            .Select((s, index) => new RankedSolicitor
            {
                Rank = index + 1,
                Name = s.Name,
                Location = s.Location,
                Rating = s.Rating?.Stars,
                ReviewCount = s.Rating?.ReviewCount ?? 0,
            })
            .ToList();

    private static List<QualityMarkStat> BuildQualityMarkStats(IReadOnlyList<Solicitor> current)
    {
        if (current.Count == 0)
        {
            return [];
        }

        return current
            .SelectMany(s => s.QualityMarks)
            .GroupBy(mark => mark, StringComparer.OrdinalIgnoreCase)
            .Select(g => new QualityMarkStat
            {
                Mark = g.Key,
                Count = g.Count(),
                Percentage = Math.Round(100.0 * g.Count() / current.Count, 1),
            })
            .OrderByDescending(stat => stat.Count)
            .ThenBy(stat => stat.Mark, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
