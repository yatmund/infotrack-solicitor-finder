using InfoTrack.Core.Solicitors;

namespace InfoTrack.UnitTests.Solicitors;

public class SolicitorDeduplicatorTests
{
    private static Solicitor Make(
        string name,
        string location,
        string? profilePath = null,
        int reviews = 0) => new()
    {
        Name = name,
        Location = location,
        ProfilePath = profilePath,
        Rating = reviews > 0 ? new Rating(4.5, reviews) : null,
    };

    [Test]
    public async Task DistinctFirms_CollapsesSameFirmAcrossLocations_ListingEveryLocation()
    {
        IReadOnlyList<Solicitor> listings =
        [
            Make("Davisons Law", "London", "/davisons-law.html", reviews: 4259),
            Make("Davisons Law", "Birmingham", "/davisons-law.html", reviews: 4259),
            Make("Levi Solicitors LLP", "Leeds", "/levi.html", reviews: 2601),
        ];

        var firms = SolicitorDeduplicator.DistinctFirms(listings);

        await Assert.That(firms.Count).IsEqualTo(2);
        await Assert.That(firms[0].Name).IsEqualTo("Davisons Law");
        await Assert.That(firms[0].Location).IsEqualTo("London, Birmingham");
        await Assert.That(firms[0].Locations).IsEquivalentTo(["London", "Birmingham"]);
        await Assert.That(firms[1].Location).IsEqualTo("Leeds");
        await Assert.That(firms[1].Locations).IsEquivalentTo(["Leeds"]);
    }

    [Test]
    public async Task DistinctFirms_CollapsesRepeatedBranchesWithinOneLocation()
    {
        // Same firm, same profile page, five branch offices in one city.
        IReadOnlyList<Solicitor> listings =
        [
            Make("Amphlett Lissimore", "London", "/amphlett-lissimore.html", reviews: 100),
            Make("Amphlett Lissimore", "London", "/amphlett-lissimore.html", reviews: 100),
            Make("Amphlett Lissimore", "London", "/amphlett-lissimore.html", reviews: 100),
        ];

        var firms = SolicitorDeduplicator.DistinctFirms(listings);

        await Assert.That(firms.Count).IsEqualTo(1);
        await Assert.That(firms[0].Location).IsEqualTo("London");
        await Assert.That(firms[0].Locations).IsEquivalentTo(["London"]);
    }

    [Test]
    public async Task DistinctFirms_KeepsDistinctFirmsThatShareNoKey()
    {
        IReadOnlyList<Solicitor> listings =
        [
            Make("Alpha Law", "London", "/alpha.html"),
            Make("Bravo Legal", "London", "/bravo.html"),
        ];

        var firms = SolicitorDeduplicator.DistinctFirms(listings);

        await Assert.That(firms.Count).IsEqualTo(2);
    }

    [Test]
    public async Task DistinctFirms_FallsBackToName_WhenNoProfileOrWebsite()
    {
        IReadOnlyList<Solicitor> listings =
        [
            Make("Charlie Solicitors", "London"),
            Make("Charlie Solicitors", "Leeds"),
        ];

        var firms = SolicitorDeduplicator.DistinctFirms(listings);

        await Assert.That(firms.Count).IsEqualTo(1);
        await Assert.That(firms[0].Location).IsEqualTo("London, Leeds");
    }
}