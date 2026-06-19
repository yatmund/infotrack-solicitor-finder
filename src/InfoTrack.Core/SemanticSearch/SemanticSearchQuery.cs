namespace InfoTrack.Core.SemanticSearch;

/// <summary>A free-text semantic search over the stored solicitors.</summary>
public sealed record SemanticSearchQuery
{
    /// <summary>The natural-language query, e.g. "friendly firm for first-time buyers".</summary>
    public required string Query { get; init; }

    /// <summary>Optional location filter, matched case-insensitively against the firm's location.</summary>
    public string? Location { get; init; }

    /// <summary>Optional lower bound on the firm's star rating (inclusive). Unrated firms are excluded.</summary>
    public double? MinRating { get; init; }

    /// <summary>Optional upper bound on the firm's star rating (inclusive). Unrated firms are excluded.</summary>
    public double? MaxRating { get; init; }

    /// <summary>Maximum number of matches to return.</summary>
    public int Limit { get; init; } = 10;
}
