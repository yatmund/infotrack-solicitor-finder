using InfoTrack.Api.Contracts;
using InfoTrack.Core.Scraping;
using InfoTrack.Core.Search;

namespace InfoTrack.Api.Endpoints;

public static class SolicitorEndpoints
{
    public static IEndpointRouteBuilder MapSolicitorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api")
            .WithTags("Solicitors");

        group.MapGet("/locations", () => Results.Ok(DefaultLocations.All))
            .WithName("GetDefaultLocations")
            .WithSummary("Returns the default set of locations seeded into the UI.");

        group.MapGet("/locations/all", async (ILocationCatalog catalog, CancellationToken cancellationToken) =>
                Results.Ok(await catalog.GetCitiesAsync(cancellationToken)))
            .WithName("GetAllCities")
            .WithSummary("Returns every city the directory advertises, discovered at runtime.");

        group.MapPost("/search", SearchAsync)
            .WithName("SearchSolicitors")
            .WithSummary("Searches conveyancing solicitors across the supplied locations and returns an insight report.");

        group.MapGet("/report", async (ISolicitorSearchService searchService, CancellationToken cancellationToken) =>
                Results.Ok(await searchService.GetCurrentReportAsync(cancellationToken)))
            .WithName("GetCurrentReport")
            .WithSummary("Returns an insight report built from the already-persisted data, without scraping.");

        return app;
    }

    private static async Task<IResult> SearchAsync(
        SearchRequestDto request,
        ISolicitorSearchService searchService,
        CancellationToken cancellationToken)
    {
        var locations = request.Locations ?? [];
        if (locations.Count == 0 || locations.All(string.IsNullOrWhiteSpace))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["locations"] = ["At least one non-empty location is required."],
            });
        }

        var result = await searchService.SearchAsync(new SearchRequest(locations), cancellationToken);
        return Results.Ok(result);
    }
}
