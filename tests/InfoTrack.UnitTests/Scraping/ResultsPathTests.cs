using InfoTrack.Infrastructure.Scraping;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace InfoTrack.UnitTests.Scraping;

public class ResultsPathTests
{
    private static SolicitorsComPageSource CreateSource()
    {
        var options = Options.Create(new SolicitorsComOptions());
        return new SolicitorsComPageSource(new HttpClient(), options, NullLogger<SolicitorsComPageSource>.Instance);
    }

    [Test]
    [Arguments("London", "conveyancing+london.html")]
    [Arguments("Birmingham", "conveyancing+birmingham.html")]
    [Arguments("  Leeds  ", "conveyancing+leeds.html")]
    [Arguments("Greater London", "conveyancing+greater+london.html")]
    public async Task BuildResultsPath_MirrorsSiteUrlScheme(string location, string expected)
    {
        var path = CreateSource().BuildResultsPath(location);
        await Assert.That(path).IsEqualTo(expected);
    }
}
