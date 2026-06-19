namespace InfoTrack.Core.SemanticSearch;

/// <summary>Summary of an indexing pass.</summary>
/// <param name="Processed">Rows examined.</param>
/// <param name="Embedded">Rows that received a new embedding.</param>
/// <param name="Skipped">Rows skipped (e.g. embeddings unavailable, or nothing to embed).</param>
public sealed record IndexingResult(int Processed, int Embedded, int Skipped);
