namespace InfoTrack.Api.Hosting;

/// <summary>How many locations the startup seeder covers.</summary>
public enum SeedScope
{
    /// <summary>Only the default locations from the brief.</summary>
    DefaultLocations,

    /// <summary>Every city advertised by the directory (discovered at runtime).</summary>
    AllCities,
}

/// <summary>Controls the startup database seeding background service.</summary>
public sealed class SeedingOptions
{
    public const string SectionName = "Seeding";

    /// <summary>When true, the database is seeded on startup by scraping the chosen locations.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// When true, the <em>initial</em> scrape on startup is skipped if data already exists
    /// (cheap restarts). Recurring cycles always scrape so new firms can be detected.
    /// </summary>
    public bool SkipIfDataExists { get; set; } = true;

    /// <summary>Which locations to seed. Defaults to every city the directory lists.</summary>
    public SeedScope Scope { get; set; } = SeedScope.AllCities;

    /// <summary>
    /// How often the seeder re-scrapes to detect newly-appearing solicitors.
    /// Set to <see cref="TimeSpan.Zero"/> (or negative) to run once on startup only.
    /// </summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Demo aid: how many synthetic "new" solicitors to inject on each monitoring cycle (never on
    /// the initial seed), so live notifications can be shown without waiting for the directory to
    /// change. 0 (the default) disables it — keep it 0 outside demos. Pair with a short
    /// <see cref="Interval"/> for a snappy demo.
    /// </summary>
    public int DemoNewSolicitorsPerCycle { get; set; }
}
