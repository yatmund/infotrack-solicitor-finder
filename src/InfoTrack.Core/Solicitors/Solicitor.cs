namespace InfoTrack.Core.Solicitors;

/// <summary>
/// A single solicitor / law firm listing scraped from a conveyancing results page.
/// </summary>
public sealed record Solicitor
{
    /// <summary>Firm or solicitor name, e.g. "HCR Law".</summary>
    public required string Name { get; init; }

    /// <summary>The search location this listing was returned under, e.g. "London".</summary>
    public required string Location { get; init; }

    /// <summary>Full postal address as advertised, if present.</summary>
    public string? Address { get; init; }

    /// <summary>Contact telephone number in the form advertised, e.g. "020 7489 6320".</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>External firm website, if linked.</summary>
    public string? Website { get; init; }

    /// <summary>Relative path to the firm's profile page on the directory, e.g. "/hcr-law.html".</summary>
    public string? ProfilePath { get; init; }

    /// <summary>Marketing blurb / description, if present.</summary>
    public string? Description { get; init; }

    /// <summary>Review rating, when the listing advertises one.</summary>
    public Rating? Rating { get; init; }

    /// <summary>
    /// Accreditations advertised against the firm (e.g. "Lexcel",
    /// "The Law Society Conveyancing Quality Scheme").
    /// </summary>
    public IReadOnlyList<string> QualityMarks { get; init; } = [];

    /// <summary>
    /// Stable identity for a firm within a location, used to diff one search run
    /// against the previous one when detecting newly appearing solicitors.
    /// </summary>
    public string Identity => $"{Location.Trim().ToLowerInvariant()}|{Name.Trim().ToLowerInvariant()}";
}
