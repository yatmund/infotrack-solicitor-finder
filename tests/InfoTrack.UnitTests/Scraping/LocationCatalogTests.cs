using InfoTrack.Infrastructure.Scraping;
using InfoTrack.UnitTests.Fixtures;

namespace InfoTrack.UnitTests.Scraping;

public class LocationCatalogTests
{
    private static List<string> ParseFixture() =>
        SolicitorsComLocationCatalog.ParseCities(FixtureLoader.Load("counties-key-locations.html"));

    [Test]
    public async Task ParseCities_ExtractsEveryFeaturedCity()
    {
        var cities = ParseFixture();

        // The key-locations page lists 21 featured cities.
        await Assert.That(cities).Count().IsEqualTo(21);
        await Assert.That(cities).Contains("London");
        await Assert.That(cities).Contains("Belfast");
        await Assert.That(cities).Contains("Manchester");
        await Assert.That(cities).Contains("Southampton");
    }

    [Test]
    public async Task ParseCities_ReturnsTitleCasedDistinctNamesInOrder()
    {
        var cities = ParseFixture();

        await Assert.That(cities).IsEquivalentTo(cities.Distinct().ToList());
        await Assert.That(cities.SequenceEqual(cities.OrderBy(c => c, StringComparer.OrdinalIgnoreCase))).IsTrue();
        await Assert.That(cities.All(c => char.IsUpper(c[0]))).IsTrue();
    }

    [Test]
    public async Task ParseCities_OnMarkupWithoutCityLinks_ReturnsEmpty()
    {
        await Assert.That(SolicitorsComLocationCatalog.ParseCities("<html><body>nothing here</body></html>")).IsEmpty();
    }
}
