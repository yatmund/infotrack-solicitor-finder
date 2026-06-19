namespace InfoTrack.Core.Scraping;

/// <summary>Tuning for the channel-based location scraper.</summary>
public sealed class ScrapeOptions
{
    public const string SectionName = "Scraping";

    /// <summary>
    /// Maximum number of locations scraped concurrently. Bounds outbound load on the
    /// source site regardless of how many locations are requested.
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = 8;
}
