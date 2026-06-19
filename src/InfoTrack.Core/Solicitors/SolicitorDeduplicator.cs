namespace InfoTrack.Core.Solicitors;

/// <summary>
/// Collapses per-location listings into one entry per firm. A firm scraped under several
/// searched locations — or listed more than once on a single results page (e.g. multiple
/// branch offices) — becomes a single record whose <see cref="Solicitor.Location"/> lists
/// every distinct location it covers. Order of first appearance is preserved so the result
/// is deterministic.
/// </summary>
public static class SolicitorDeduplicator
{
    public static IReadOnlyList<Solicitor> DistinctFirms(IReadOnlyList<Solicitor> solicitors)
    {
        ArgumentNullException.ThrowIfNull(solicitors);

        var order = new List<string>();
        var groups = new Dictionary<string, List<Solicitor>>();

        foreach (var solicitor in solicitors)
        {
            if (!groups.TryGetValue(solicitor.FirmKey, out var listings))
            {
                listings = [];
                groups[solicitor.FirmKey] = listings;
                order.Add(solicitor.FirmKey);
            }

            listings.Add(solicitor);
        }

        return order.Select(key => Merge(groups[key])).ToList();
    }

    private static Solicitor Merge(List<Solicitor> listings)
    {
        var locations = listings
            .Select(s => s.Location.Trim())
            .Where(location => location.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (listings.Count == 1)
        {
            return listings[0] with { Locations = locations };
        }

        // The most-reviewed listing is the canonical record — its rating and contact details
        // are the most authoritative — but we surface every location the firm covers.
        var representative = listings
            .OrderByDescending(s => s.Rating?.ReviewCount ?? -1)
            .First();

        return representative with
        {
            Location = string.Join(", ", locations),
            Locations = locations,
        };
    }
}