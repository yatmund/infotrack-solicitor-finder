using InfoTrack.Core.Scraping;
using Microsoft.Extensions.Logging;

namespace InfoTrack.Infrastructure.Scraping;

/// <summary>
/// Discovers the directory's featured cities by reading its key-locations page, where each
/// city is linked as <c>/counties-key+{city}.html</c>.
/// </summary>
public sealed partial class SolicitorsComLocationCatalog(
    HttpClient httpClient,
    ILogger<SolicitorsComLocationCatalog> logger) : ILocationCatalog
{
    private const string CatalogPath = "counties-key-locations.html";
    private const string LinkMarker = "counties-key+";

    public async Task<IReadOnlyList<string>> GetCitiesAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(CatalogPath, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var cities = ParseCities(html);

        Log.Discovered(logger, cities.Count);
        return cities;
    }

    /// <summary>Extracts and tidies the city names from the key-locations markup.</summary>
    internal static List<string> ParseCities(string html)
    {
        // SortedSet de-duplicates case-insensitively and yields names in alphabetical order.
        var cities = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var search = 0;

        while (true)
        {
            var start = html.IndexOf(LinkMarker, search, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                break;
            }

            start += LinkMarker.Length;
            var end = html.IndexOf(".html", start, StringComparison.OrdinalIgnoreCase);
            if (end < 0)
            {
                break;
            }

            search = end;
            var city = Prettify(html[start..end]);
            if (city is not null)
            {
                cities.Add(city);
            }
        }

        return [.. cities];
    }

    /// <summary>Turns a URL slug such as "milton+keynes" into a display name "Milton Keynes".</summary>
    private static string? Prettify(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug) || slug.Contains('/', StringComparison.Ordinal))
        {
            return null;
        }

        var words = slug
            .Replace('+', ' ')
            .Replace('-', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (words.Length == 0)
        {
            return null;
        }

        return string.Join(' ', words.Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information, Message = "Discovered {CityCount} cities from the location catalogue")]
        public static partial void Discovered(ILogger logger, int cityCount);
    }
}
