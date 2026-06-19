namespace InfoTrack.Core.SemanticSearch;

/// <summary>The outcome of a semantic search, including how the matches were produced.</summary>
/// <param name="Matches">The ranked matches.</param>
/// <param name="UsedVectorSearch">
/// <c>true</c> when embeddings drove the ranking; <c>false</c> when it fell back to keyword search.
/// </param>
public sealed record SemanticSearchResult(IReadOnlyList<SemanticMatch> Matches, bool UsedVectorSearch);
