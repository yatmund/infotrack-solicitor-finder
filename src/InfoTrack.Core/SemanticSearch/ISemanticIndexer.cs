namespace InfoTrack.Core.SemanticSearch;

/// <summary>
/// Backfills semantic-search data: enriches firms from their websites and generates embeddings
/// for rows that don't yet have one. Safe to run repeatedly — it only touches pending rows.
/// </summary>
public interface ISemanticIndexer
{
    /// <summary>
    /// Indexes solicitor rows that are missing an embedding.
    /// </summary>
    /// <param name="maxRows">Optional cap on rows processed this pass; null processes all pending.</param>
    Task<IndexingResult> IndexPendingAsync(
        int? maxRows = null,
        CancellationToken cancellationToken = default);
}
