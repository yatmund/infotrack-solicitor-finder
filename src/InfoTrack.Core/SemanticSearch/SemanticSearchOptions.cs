namespace InfoTrack.Core.SemanticSearch;

/// <summary>Configuration for the semantic-search feature (bound from the "SemanticSearch" section).</summary>
public sealed class SemanticSearchOptions
{
    public const string SectionName = "SemanticSearch";

    /// <summary>
    /// Master switch. When false, no embeddings or website crawling happen during seeding, and the
    /// search endpoint serves keyword results only. On by default; the integration-test host and
    /// the AppHost "enable-semantic-search" parameter can turn it off.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Default number of matches returned by a search when the caller doesn't specify.</summary>
    public int DefaultLimit { get; set; } = 10;

    /// <summary>Upper bound on matches a single search may return.</summary>
    public int MaxLimit { get; set; } = 50;

    /// <summary>How many rows the indexer embeds per batch.</summary>
    public int IndexingBatchSize { get; set; } = 32;

    /// <summary>When true, the indexer runs automatically after the database seeder completes.</summary>
    public bool IndexOnStartup { get; set; } = true;
}
