using InfoTrack.Api.Contracts;
using InfoTrack.Core.SemanticSearch;

namespace InfoTrack.Api.Endpoints;

public static class SemanticSearchEndpoints
{
    public static IEndpointRouteBuilder MapSemanticSearchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/search").WithTags("Semantic search");

        group.MapPost("/semantic", SemanticSearchAsync)
            .WithName("SemanticSearch")
            .WithSummary("Ranks stored solicitors by relevance to a natural-language query.");

        group.MapPost("/semantic/reindex", ReindexAsync)
            .WithName("ReindexSemanticSearch")
            .WithSummary("Backfills embeddings for stored solicitors that don't yet have one.");

        return app;
    }

    private static async Task<IResult> SemanticSearchAsync(
        SemanticSearchRequestDto request,
        ISemanticSearch semanticSearch,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["query"] = ["A non-empty query is required."],
            });
        }

        var query = new SemanticSearchQuery
        {
            Query = request.Query.Trim(),
            Location = request.Location,
            MinRating = request.MinRating,
            MaxRating = request.MaxRating,
            Limit = request.Limit ?? 0, // 0 ⇒ the search applies its configured default.
        };

        var result = await semanticSearch.SearchAsync(query, cancellationToken);
        var response = new SemanticSearchResponseDto(
            [.. result.Matches.Select(match => new SemanticMatchDto(match.Solicitor, match.Score))],
            result.UsedVectorSearch);

        return Results.Ok(response);
    }

    private static async Task<IResult> ReindexAsync(
        ISemanticIndexer indexer,
        CancellationToken cancellationToken)
    {
        var result = await indexer.IndexPendingAsync(cancellationToken: cancellationToken);
        return Results.Ok(result);
    }
}
