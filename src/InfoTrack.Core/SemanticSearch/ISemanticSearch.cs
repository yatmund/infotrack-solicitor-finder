namespace InfoTrack.Core.SemanticSearch;

/// <summary>Ranks stored solicitors by relevance to a natural-language query.</summary>
public interface ISemanticSearch
{
    /// <summary>
    /// Returns the most relevant firms for <paramref name="query"/>. Uses vector similarity when
    /// embeddings are available, otherwise falls back to a keyword filter so callers always get results.
    /// </summary>
    Task<SemanticSearchResult> SearchAsync(
        SemanticSearchQuery query,
        CancellationToken cancellationToken = default);
}
