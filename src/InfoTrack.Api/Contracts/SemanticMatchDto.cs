using InfoTrack.Core.Solicitors;

namespace InfoTrack.Api.Contracts;

/// <summary>A single semantic-search hit returned to the client.</summary>
/// <param name="Solicitor">The matched firm.</param>
/// <param name="Score">Relevance in [0, 1]; higher is better.</param>
public sealed record SemanticMatchDto(Solicitor Solicitor, double Score);
