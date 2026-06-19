using InfoTrack.Core.Solicitors;
using InfoTrack.Infrastructure.Scraping;
using InfoTrack.UnitTests.Fixtures;

namespace InfoTrack.UnitTests.Parsing;

public class SolicitorsComHtmlParserTests
{
    private static readonly SolicitorsComHtmlParser Parser = new();

    private static IReadOnlyList<Solicitor> ParseLondonFixture() =>
        Parser.Parse(FixtureLoader.Load("conveyancing-london.html"), "London");

    [Test]
    public async Task Parse_RealLondonPage_ExtractsEveryListing()
    {
        var solicitors = ParseLondonFixture();

        // The fixture contains 37 <div class="result-item"> blocks, each a real firm.
        await Assert.That(solicitors).Count().IsEqualTo(37);
        await Assert.That(solicitors.Select(s => s.Location).Distinct()).IsEquivalentTo(["London"]);
        await Assert.That(solicitors.All(s => !string.IsNullOrWhiteSpace(s.Name))).IsTrue();
    }

    [Test]
    public async Task Parse_FirstListing_HasFullyPopulatedContactDetails()
    {
        var hcr = ParseLondonFixture().First(s => s.Name == "HCR Law");

        await Assert.That(hcr.PhoneNumber).IsEqualTo("020 7489 6320");
        await Assert.That(hcr.Address).Contains("51 Lime Street");
        await Assert.That(hcr.Address).Contains("EC3M 7DQ");
        await Assert.That(hcr.ProfilePath).IsEqualTo("/hcr-law.html");
        await Assert.That(hcr.Website).IsEqualTo("https://www.hcrlaw.com/office/london-international-hq/");
    }

    [Test]
    public async Task Parse_FirstListing_ParsesHalfStarRatingAndReviewCount()
    {
        var hcr = ParseLondonFixture().First(s => s.Name == "HCR Law");

        // HCR Law shows 3 full + 1 half + 1 empty star, and (220) reviews.
        await Assert.That(hcr.Rating).IsNotNull();
        await Assert.That(hcr.Rating!.Value.Stars).IsEqualTo(3.5);
        await Assert.That(hcr.Rating!.Value.ReviewCount).IsEqualTo(220);
    }

    [Test]
    public async Task Parse_FirstListing_ExtractsQualityMarksFromBadgeTooltip()
    {
        var hcr = ParseLondonFixture().First(s => s.Name == "HCR Law");

        await Assert.That(hcr.QualityMarks).Contains("Lexcel");
        await Assert.That(hcr.QualityMarks).Contains("The Law Society Conveyancing Quality Scheme");
    }

    [Test]
    public async Task Parse_ListingWithoutRatingOrBadge_LeavesThoseFieldsEmpty()
    {
        const string html = """
            <div class="result-item">
                <div class="top-holder">
                    <span class="h2">Nondescript Legal Ltd</span>
                    <div class="phone-block mobile-hidden">
                        <span>Phone:</span>
                        <a rel="noindex" href="tel:01234567890">01234 567890</a>
                    </div>
                </div>
                <a href="/nondescript-legal.html" class="link-map"><address>1 High Street, Leeds LS1 1AA</address></a>
                <p>A short blurb.</p>
            </div>
            """;

        var result = Parser.Parse(html, "Leeds").Single();

        await Assert.That(result.Name).IsEqualTo("Nondescript Legal Ltd");
        await Assert.That(result.PhoneNumber).IsEqualTo("01234 567890");
        await Assert.That(result.Rating).IsNull();
        await Assert.That(result.QualityMarks).IsEmpty();
        await Assert.That(result.ProfilePath).IsEqualTo("/nondescript-legal.html");
    }

    [Test]
    public async Task Parse_DecodesHtmlEntitiesInText()
    {
        const string html = """
            <div class="result-item">
                <div class="top-holder"><span class="h2">Smith &amp; Jones LLP</span></div>
                <address>Unit 5, King&#39;s Road, Bristol BS1 4ND</address>
            </div>
            """;

        var result = Parser.Parse(html, "Bristol").Single();

        await Assert.That(result.Name).IsEqualTo("Smith & Jones LLP");
        await Assert.That(result.Address).Contains("King's Road");
    }

    [Test]
    public async Task Parse_EmptyOrIrrelevantHtml_ReturnsNothing()
    {
        await Assert.That(Parser.Parse("<html><body>no results here</body></html>", "London")).IsEmpty();
    }
}
