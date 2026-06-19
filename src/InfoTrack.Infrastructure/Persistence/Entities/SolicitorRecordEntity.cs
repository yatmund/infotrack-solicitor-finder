using Pgvector;

namespace InfoTrack.Infrastructure.Persistence.Entities;

/// <summary>
/// A solicitor firm, stored once and kept current via upsert (unique by location + name).
/// </summary>
public sealed class SolicitorRecordEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Website { get; set; }

    public string? ProfilePath { get; set; }

    public string? Description { get; set; }

    public double? Stars { get; set; }

    public int? ReviewCount { get; set; }

    /// <summary>Accreditations, stored as a Postgres text[] array.</summary>
    public List<string> QualityMarks { get; set; } = [];

    /// <summary>
    /// Semantic-search embedding of the firm's document (all-MiniLM-L6-v2, 384-dim).
    /// Null until the row has been indexed; queried with cosine distance via pgvector.
    /// </summary>
    public Vector? Embedding { get; set; }

    /// <summary>When the embedding (and enrichment) were last generated.</summary>
    public DateTimeOffset? IndexedAt { get; set; }

    /// <summary>When this firm was first discovered — used to flag newly-appearing leads.</summary>
    public DateTimeOffset FirstSeenAt { get; set; }

    /// <summary>When this firm was last seen in a scrape.</summary>
    public DateTimeOffset LastSeenAt { get; set; }
}
