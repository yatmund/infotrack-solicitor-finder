using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.SemanticSearch;

/// <summary>A single search hit: the firm and how well it matched.</summary>
/// <param name="Solicitor">The matched firm.</param>
/// <param name="Score">
/// Relevance in [0, 1] (cosine similarity for vector search); higher is better.
/// </param>
public sealed record SemanticMatch(Solicitor Solicitor, double Score);
