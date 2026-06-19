namespace InfoTrack.Api.Contracts;

/// <summary>Request body for POST /api/search/semantic.</summary>
/// <param name="Query">Natural-language query, e.g. "firm experienced with new-build leasehold".</param>
/// <param name="Location">Optional location filter.</param>
/// <param name="MinRating">Optional inclusive lower bound on star rating (unrated firms excluded).</param>
/// <param name="MaxRating">Optional inclusive upper bound on star rating (unrated firms excluded).</param>
/// <param name="Limit">Optional maximum number of matches; the server applies a default when omitted.</param>
public sealed record SemanticSearchRequestDto(
    string? Query,
    string? Location,
    double? MinRating,
    double? MaxRating,
    int? Limit);
