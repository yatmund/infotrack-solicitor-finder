using System.Net;
using System.Net.Http.Json;
using InfoTrack.Core.Search;
using InfoTrack.IntegrationTests.Fixtures;
using InfoTrack.IntegrationTests.Infrastructure;

namespace InfoTrack.IntegrationTests;

[ClassDataSource<PostgresFixture>(Shared = SharedType.PerAssembly)]
public class SearchEndpointTests(PostgresFixture postgres)
{
    private static readonly string LondonHtml = FixtureLoader.Load("conveyancing-london.html");

    private async Task<SolicitorApiFactory> CreateFactoryAsync() =>
        new(await postgres.CreateDatabaseAsync(), LondonHtml);

    [Test]
    public async Task Post_Search_ReturnsInsightReportAndPersists()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/search", new { locations = new[] { "London" } });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SolicitorSearchResult>();
        await Assert.That(result).IsNotNull();
        // 37 raw listings in the fixture collapse to 29 distinct firms (several firms are
        // listed multiple times — e.g. Amphlett Lissimore has five branch offices).
        await Assert.That(result!.Report.TotalSolicitors).IsEqualTo(29);
        await Assert.That(result.Solicitors.Count).IsEqualTo(29);
        await Assert.That(result.Report.ByLocation[0].Location).IsEqualTo("London");
        await Assert.That(result.Report.TopRated).IsNotEmpty();
    }

    [Test]
    public async Task Get_Report_BeforeAnySearch_ReturnsEmptyReport()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var result = await client.GetFromJsonAsync<SolicitorSearchResult>("/api/report");

        await Assert.That(result).IsNotNull();
        await Assert.That(result!.Report.TotalSolicitors).IsEqualTo(0);
        await Assert.That(result.Solicitors).IsEmpty();
    }

    [Test]
    public async Task Get_Report_AfterSearch_ReturnsPersistedDataWithoutScraping()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        // Populate the database via a search, then read it back through the no-scrape endpoint.
        await client.PostAsJsonAsync("/api/search", new { locations = new[] { "London" } });

        var result = await client.GetFromJsonAsync<SolicitorSearchResult>("/api/report");

        await Assert.That(result).IsNotNull();
        await Assert.That(result!.Report.TotalSolicitors).IsEqualTo(29);
        await Assert.That(result.Solicitors.Count).IsEqualTo(29);
        await Assert.That(result.Report.ByLocation[0].Location).IsEqualTo("London");
        // No diff is computed on a plain read.
        await Assert.That(result.Report.NewSinceLastRun).IsEmpty();
    }

    [Test]
    public async Task Post_Search_WithNoLocations_ReturnsValidationProblem()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/search", new { locations = Array.Empty<string>() });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Get_Locations_ReturnsSeededDefaults()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var locations = await client.GetFromJsonAsync<string[]>("/api/locations");

        await Assert.That(locations).IsNotNull();
        await Assert.That(locations!).Contains("London");
        await Assert.That(locations!).Contains("Bristol");
    }
}
