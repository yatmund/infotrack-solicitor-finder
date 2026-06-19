using InfoTrack.Core.Search;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.Api.Hosting;

/// <summary>
/// Generates synthetic "new" solicitor firms for demonstrating live notifications. Each firm has
/// a unique identity driven by its sequence number, so every monitoring cycle yields genuinely-new
/// leads (rather than re-detecting the same firms). Firms are spread across the default locations
/// so they appear under real cities and in the location filter.
/// </summary>
public static class DemoSolicitorGenerator
{
    private static readonly IReadOnlyList<string> Locations = DefaultLocations.All;

    /// <summary>Creates <paramref name="count"/> firms numbered from <paramref name="startSequence"/>.</summary>
    public static IReadOnlyList<Solicitor> Create(int count, int startSequence)
    {
        if (count <= 0)
        {
            return [];
        }

        var firms = new List<Solicitor>(count);
        for (var i = 0; i < count; i++)
        {
            var sequence = startSequence + i;
            firms.Add(new Solicitor
            {
                Name = $"Demo Conveyancing #{sequence}",
                Location = Locations[sequence % Locations.Count],
                Address = "1 Demo Street",
                PhoneNumber = "020 0000 0000",
                Website = "https://example.com/demo",
                ProfilePath = $"/demo-{sequence}.html",
                Description = "Synthetic firm injected to demonstrate live notifications.",
                Rating = new Rating(5.0, 10 + sequence),
                QualityMarks = ["The Law Society Conveyancing Quality Scheme"],
            });
        }

        return firms;
    }
}
