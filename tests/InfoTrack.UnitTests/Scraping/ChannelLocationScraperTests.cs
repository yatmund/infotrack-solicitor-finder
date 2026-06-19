using InfoTrack.Core.Scraping;
using InfoTrack.Infrastructure.Scraping;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace InfoTrack.UnitTests.Scraping;

public class ChannelLocationScraperTests
{
    private sealed class StubPageSource(Func<string, string> htmlFor) : ISolicitorPageSource
    {
        public Task<string> FetchResultsHtmlAsync(string location, CancellationToken cancellationToken = default) =>
            Task.FromResult(htmlFor(location));
    }

    private static string OneFirmPage(string location) =>
        $"""<div class="result-item"><div class="top-holder"><span class="h2">{location} Law</span></div></div>""";

    private static ChannelLocationScraper CreateScraper(ISolicitorPageSource pageSource) =>
        new(
            pageSource,
            new SolicitorsComHtmlParser(),
            Options.Create(new ScrapeOptions { MaxDegreeOfParallelism = 4 }),
            NullLogger<ChannelLocationScraper>.Instance);

    [Test]
    public async Task ScrapeAsync_AggregatesResultsAcrossAllLocations()
    {
        var scraper = CreateScraper(new StubPageSource(OneFirmPage));

        var results = await scraper.ScrapeAsync(["London", "Leeds", "Bristol"]);

        await Assert.That(results).Count().IsEqualTo(3);
        await Assert.That(results.Select(s => s.Location)).IsEquivalentTo(["London", "Leeds", "Bristol"]);
    }

    [Test]
    public async Task ScrapeAsync_WhenOneLocationFails_StillReturnsTheRest()
    {
        var scraper = CreateScraper(new StubPageSource(location =>
            location == "Leeds" ? throw new InvalidOperationException("boom") : OneFirmPage(location)));

        var results = await scraper.ScrapeAsync(["London", "Leeds", "Bristol"]);

        await Assert.That(results.Select(s => s.Location)).IsEquivalentTo(["London", "Bristol"]);
    }

    [Test]
    public async Task ScrapeAsync_WithNoLocations_ReturnsEmpty()
    {
        var scraper = CreateScraper(new StubPageSource(OneFirmPage));

        await Assert.That(await scraper.ScrapeAsync([])).IsEmpty();
    }
}
