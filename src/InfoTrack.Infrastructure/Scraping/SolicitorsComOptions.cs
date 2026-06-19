namespace InfoTrack.Infrastructure.Scraping;

/// <summary>
/// Configuration for the solicitors.com source. Bound from the "SolicitorsCom"
/// configuration section.
/// </summary>
public sealed class SolicitorsComOptions
{
    public const string SectionName = "SolicitorsCom";

    /// <summary>Site root. Results pages are resolved relative to this.</summary>
    public Uri BaseAddress { get; set; } = new("https://www.solicitors.com/");

    /// <summary>The area-of-law slug used in the results URL (e.g. "conveyancing").</summary>
    public string AreaOfLaw { get; set; } = "conveyancing";

    /// <summary>User-Agent sent with requests; the site rejects an empty agent.</summary>
    public string UserAgent { get; set; } =
        "Mozilla/5.0 (compatible; InfoTrackSolicitorFinder/1.0; +https://infotrack.co.uk)";

    /// <summary>Per-request timeout.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(20);
}
