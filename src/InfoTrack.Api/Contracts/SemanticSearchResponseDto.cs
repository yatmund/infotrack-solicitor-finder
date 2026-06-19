namespace InfoTrack.Api.Contracts;

/// <summary>Response body for POST /api/search/semantic.</summary>
/// <param name="Matches">Ranked matches, best first.</param>
/// <param name="UsedVectorSearch">
/// <c>true</c> when embeddings drove the ranking; <c>false</c> for the keyword fallback.
/// </param>
public sealed record SemanticSearchResponseDto(
    IReadOnlyList<SemanticMatchDto> Matches,
    bool UsedVectorSearch);
