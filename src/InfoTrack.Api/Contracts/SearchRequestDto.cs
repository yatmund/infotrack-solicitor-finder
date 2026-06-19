namespace InfoTrack.Api.Contracts;

/// <summary>Request body for POST /api/search.</summary>
/// <param name="Locations">Locations to search for conveyancing solicitors.</param>
public sealed record SearchRequestDto(IReadOnlyList<string>? Locations);
