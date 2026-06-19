using System.Net;
using System.Net.Http.Json;
using InfoTrack.Api.Contracts;
using InfoTrack.Core.Persistence;
using InfoTrack.Core.SemanticSearch;
using InfoTrack.Core.Solicitors;
using InfoTrack.IntegrationTests.Fixtures;
using InfoTrack.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace InfoTrack.IntegrationTests;

[ClassDataSource<PostgresFixture>(Shared = SharedType.PerAssembly)]
public class SemanticSearchEndpointTests(PostgresFixture postgres)
{
    private static readonly string LondonHtml = FixtureLoader.Load("conveyancing-london.html");

    private static readonly IReadOnlyList<Solicitor> Firms =
    [
        new()
        {
            Name = "Leasehold Experts",
            Location = "Testville",
            Description = "Specialists in new-build leasehold conveyancing and shared ownership.",
        },
        new()
        {
            Name = "Family Law Co",
            Location = "Testville",
            Description = "Divorce, custody and family law matters.",
        },
    ];

    private async Task<SolicitorApiFactory> CreateFactoryAsync() =>
        new(await postgres.CreateDatabaseAsync(), LondonHtml);

    [Test]
    public async Task Post_SemanticSearch_AfterIndexing_RanksByMeaning()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        await SeedFirmsAsync(factory);
        await ReindexAsync(factory);

        var response = await client.PostAsJsonAsync(
            "/api/search/semantic",
            new { query = "leasehold conveyancing", limit = 5 });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SemanticSearchResponseDto>();
        await Assert.That(result).IsNotNull();
        await Assert.That(result!.UsedVectorSearch).IsTrue();
        await Assert.That(result.Matches).IsNotEmpty();
        await Assert.That(result.Matches[0].Solicitor.Name).IsEqualTo("Leasehold Experts");
    }

    [Test]
    public async Task Post_SemanticSearch_WithoutEmbeddings_FallsBackToKeyword()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        await SeedFirmsAsync(factory);
        // Deliberately skip indexing: no embeddings exist, so the keyword fallback must answer.

        var response = await client.PostAsJsonAsync(
            "/api/search/semantic",
            new { query = "leasehold" });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SemanticSearchResponseDto>();
        await Assert.That(result).IsNotNull();
        await Assert.That(result!.UsedVectorSearch).IsFalse();
        await Assert.That(result.Matches).IsNotEmpty();
        await Assert.That(result.Matches[0].Solicitor.Name).IsEqualTo("Leasehold Experts");
    }

    [Test]
    public async Task Post_SemanticSearch_RespectsMaxRatingFilter()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        Solicitor[] firms =
        [
            new() { Name = "Low Star Law", Location = "Ratingsford", Description = "conveyancing specialists", Rating = new Rating(2.0, 10) },
            new() { Name = "High Star Law", Location = "Ratingsford", Description = "conveyancing specialists", Rating = new Rating(4.8, 50) },
            new() { Name = "Unrated Law", Location = "Ratingsford", Description = "conveyancing specialists" },
        ];

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISolicitorRepository>();
            await repository.UpsertAsync(firms, DateTimeOffset.UtcNow);
            var indexer = scope.ServiceProvider.GetRequiredService<ISemanticIndexer>();
            await indexer.IndexPendingAsync();
        }

        var response = await client.PostAsJsonAsync(
            "/api/search/semantic",
            new { query = "conveyancing", location = "Ratingsford", maxRating = 3.0 });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SemanticSearchResponseDto>();
        await Assert.That(result).IsNotNull();
        await Assert.That(result!.Matches).IsNotEmpty();
        // Only the 2★ firm qualifies; the 4.8★ and the unrated firm are excluded.
        await Assert.That(result.Matches.All(match => match.Solicitor.Rating is { Stars: <= 3 })).IsTrue();
        await Assert.That(result.Matches.Any(match => match.Solicitor.Name == "Low Star Law")).IsTrue();
    }

    [Test]
    public async Task Post_SemanticSearch_WithBlankQuery_ReturnsValidationProblem()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/search/semantic", new { query = "  " });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
    }

    private static async Task SeedFirmsAsync(SolicitorApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ISolicitorRepository>();
        await repository.UpsertAsync(Firms, DateTimeOffset.UtcNow);
    }

    private static async Task ReindexAsync(SolicitorApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var indexer = scope.ServiceProvider.GetRequiredService<ISemanticIndexer>();
        await indexer.IndexPendingAsync();
    }
}
