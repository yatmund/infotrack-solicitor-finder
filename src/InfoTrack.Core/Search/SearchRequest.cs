namespace InfoTrack.Core.Search;

/// <summary>
/// A request to search the conveyancing directory across one or more locations.
/// </summary>
/// <param name="Locations">The locations to search. Order is preserved in the response.</param>
public sealed record SearchRequest(IReadOnlyList<string> Locations);
