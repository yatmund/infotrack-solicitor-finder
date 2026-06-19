using InfoTrack.Core.Reporting;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.UnitTests.Reporting;

public class ReportBuilderTests
{
    private static readonly DateTimeOffset GeneratedAt = new(2026, 6, 18, 9, 0, 0, TimeSpan.Zero);
    private readonly ReportBuilder _builder = new();

    private static Solicitor Make(string name, string location, double? stars, int reviews, params string[] marks) => new()
    {
        Name = name,
        Location = location,
        Rating = stars is { } s ? new Rating(s, reviews) : null,
        QualityMarks = marks,
    };

    private static IReadOnlyList<Solicitor> Sample() =>
    [
        Make("Alpha Law", "London", 4.5, 100, "Lexcel", "CQS"),
        Make("Bravo Legal", "London", 5.0, 50, "CQS"),
        Make("Charlie Solicitors", "London", null, 0),
        Make("Delta LLP", "Leeds", 3.0, 10, "Lexcel"),
    ];

    [Test]
    public async Task Build_ComputesHeadlineTotals()
    {
        var report = _builder.Build(Sample(), [], ["London", "Leeds"], GeneratedAt);

        await Assert.That(report.TotalSolicitors).IsEqualTo(4);
        await Assert.That(report.LocationsSearched).IsEqualTo(2);
        await Assert.That(report.GeneratedAt).IsEqualTo(GeneratedAt);
        // Mean of the three rated firms: (4.5 + 5.0 + 3.0) / 3 = 4.17 (2dp).
        await Assert.That(report.AverageRating).IsEqualTo(4.17);
    }

    [Test]
    public async Task Build_ProducesPerLocationInsightsInRequestOrder()
    {
        var report = _builder.Build(Sample(), [], ["London", "Leeds"], GeneratedAt);

        var london = report.ByLocation[0];
        await Assert.That(london.Location).IsEqualTo("London");
        await Assert.That(london.Count).IsEqualTo(3);
        await Assert.That(london.AverageRating).IsEqualTo(4.75);
        await Assert.That(london.TotalReviews).IsEqualTo(150);
        await Assert.That(london.TopRated!.Name).IsEqualTo("Bravo Legal");

        var leeds = report.ByLocation[1];
        await Assert.That(leeds.Count).IsEqualTo(1);
        await Assert.That(leeds.TopRated!.Name).IsEqualTo("Delta LLP");
    }

    [Test]
    public async Task Build_RanksNationallyByRatingThenByReviews()
    {
        var report = _builder.Build(Sample(), [], ["London", "Leeds"], GeneratedAt);

        await Assert.That(report.TopRated[0].Name).IsEqualTo("Bravo Legal");   // 5.0
        await Assert.That(report.TopRated[1].Name).IsEqualTo("Alpha Law");     // 4.5
        await Assert.That(report.TopRated[2].Name).IsEqualTo("Delta LLP");     // 3.0
        await Assert.That(report.TopRated).Count().IsEqualTo(3);              // unrated firm excluded

        await Assert.That(report.MostReviewed[0].Name).IsEqualTo("Alpha Law"); // 100
        await Assert.That(report.MostReviewed[1].Name).IsEqualTo("Bravo Legal"); // 50
    }

    [Test]
    public async Task Build_AggregatesQualityMarkCoverage()
    {
        var report = _builder.Build(Sample(), [], ["London", "Leeds"], GeneratedAt);

        var cqs = report.QualityMarks.First(m => m.Mark == "CQS");
        await Assert.That(cqs.Count).IsEqualTo(2);
        await Assert.That(cqs.Percentage).IsEqualTo(50.0); // 2 of 4 firms

        var lexcel = report.QualityMarks.First(m => m.Mark == "Lexcel");
        await Assert.That(lexcel.Count).IsEqualTo(2);
    }

    [Test]
    public async Task Build_WithNoNewFirms_ReportsEmptyNewSinceLastRun()
    {
        var report = _builder.Build(Sample(), [], ["London", "Leeds"], GeneratedAt);

        await Assert.That(report.NewSinceLastRun).IsEmpty();
    }

    [Test]
    public async Task Build_PassesThroughNewSinceLastRun()
    {
        // New-firm detection now lives in the repository upsert; the builder just surfaces the list.
        IReadOnlyList<Solicitor> newFirms =
        [
            Make("Bravo Legal", "London", 5.0, 50, "CQS"),
            Make("Delta LLP", "Leeds", 3.0, 10, "Lexcel"),
        ];

        var report = _builder.Build(Sample(), newFirms, ["London", "Leeds"], GeneratedAt);

        var newNames = report.NewSinceLastRun.Select(s => s.Name).ToList();
        await Assert.That(newNames).IsEquivalentTo(["Bravo Legal", "Delta LLP"]);
    }
}
