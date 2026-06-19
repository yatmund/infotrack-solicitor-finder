using System.Globalization;
using InfoTrack.Core.Scraping;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.Infrastructure.Scraping;

/// <summary>
/// Parses solicitors.com conveyancing results pages into <see cref="Solicitor"/> records.
///
/// The results page lays each firm out as a <c>&lt;div class="result-item"&gt;</c> block. We
/// locate each block by balanced-tag matching and then pull individual fields out with small,
/// explicit string operations. No third-party HTML library is used by design.
/// </summary>
public sealed class SolicitorsComHtmlParser : ISolicitorHtmlParser
{
    private const string ResultItemMarker = "<div class=\"result-item\">";

    public IReadOnlyList<Solicitor> Parse(string html, string location)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);

        var results = new List<Solicitor>();
        var search = 0;

        while (true)
        {
            var start = html.IndexOf(ResultItemMarker, search, StringComparison.Ordinal);
            if (start < 0)
            {
                break;
            }

            var end = Html.MatchingDivEnd(html, start);
            var block = html[start..end];
            search = end;

            var solicitor = ParseBlock(block, location);
            if (solicitor is not null)
            {
                results.Add(solicitor);
            }
        }

        return results;
    }

    private static Solicitor? ParseBlock(string block, string location)
    {
        // The firm name is the text node inside the <span class="h2"> element, before any
        // nested badge/rating markup. A block without a name is not a real listing.
        var name = Html.Clean(Html.Between(block, "<span class=\"h2\">", "<"));
        if (name is null)
        {
            return null;
        }

        return new Solicitor
        {
            Name = name,
            Location = location,
            Address = ParseAddress(block),
            PhoneNumber = ParsePhone(block),
            Website = ParseWebsite(block),
            ProfilePath = ParseProfilePath(block),
            Description = ParseDescription(block),
            Rating = ParseRating(block),
            QualityMarks = ParseQualityMarks(block),
        };
    }

    private static string? ParseAddress(string block) =>
        Html.Clean(Html.Between(block, "<address>", "</address>"));

    private static string? ParsePhone(string block)
    {
        var telIndex = block.IndexOf("href=\"tel:", StringComparison.Ordinal);
        if (telIndex < 0)
        {
            return null;
        }

        // Prefer the human-formatted anchor text ("020 7489 6320") over the raw tel: value.
        var display = Html.Clean(Html.Between(block, ">", "</a>", telIndex));
        if (display is not null)
        {
            return display;
        }

        var raw = Html.AttributeValue(block, "href", telIndex);
        return raw is null ? null : Html.Clean(raw.Replace("tel:", string.Empty, StringComparison.Ordinal));
    }

    private static string? ParseWebsite(string block)
    {
        // The external website link is the list-item whose anchor text is "Website".
        var labelIndex = block.IndexOf("Website</a>", StringComparison.Ordinal);
        if (labelIndex < 0)
        {
            return null;
        }

        var href = Html.HrefEndingBefore(block, labelIndex);
        return href is not null && href.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? href : null;
    }

    private static string? ParseProfilePath(string block)
    {
        var mapIndex = block.IndexOf("class=\"link-map\"", StringComparison.Ordinal);
        return mapIndex < 0 ? null : Html.HrefEndingBefore(block, mapIndex);
    }

    private static string? ParseDescription(string block)
    {
        var from = Html.IndexAfter(block, "</address>");
        return Html.Clean(Html.Between(block, "<p>", "</p>", from < 0 ? 0 : from));
    }

    private static Rating? ParseRating(string block)
    {
        var reviews = Html.Between(block, "class=\"rev-results\">", "</span>");
        if (reviews is null)
        {
            return null;
        }

        var stars = Html.Count(reviews, "star-full") + (0.5 * Html.Count(reviews, "star-half"));
        var reviewCount = ParseReviewCount(reviews);

        // A block can carry the rating widget with no stars and no count; treat that as unrated.
        return stars == 0 && reviewCount == 0 ? null : new Rating(stars, reviewCount);
    }

    private static int ParseReviewCount(string reviews)
    {
        var open = reviews.LastIndexOf('(');
        if (open < 0)
        {
            return 0;
        }

        var close = reviews.IndexOf(')', open);
        if (close < 0)
        {
            return 0;
        }

        Span<char> digits = stackalloc char[close - open];
        var length = 0;
        foreach (var c in reviews.AsSpan(open + 1, close - open - 1))
        {
            if (char.IsDigit(c))
            {
                digits[length++] = c;
            }
        }

        return length == 0
            ? 0
            : int.Parse(digits[..length], NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private static List<string> ParseQualityMarks(string block)
    {
        var tickIndex = block.IndexOf("class=\"greentick\"", StringComparison.Ordinal);
        if (tickIndex < 0)
        {
            return [];
        }

        var title = Html.AttributeValue(block, "title", tickIndex);
        if (title is null)
        {
            return [];
        }

        const string marker = "quality marks:";
        var markerIndex = title.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex < 0)
        {
            return [];
        }

        var body = title[(markerIndex + marker.Length)..];

        return body
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => Html.Clean(line.TrimEnd('.')))
            .Where(mark => !string.IsNullOrEmpty(mark))
            .Select(mark => mark!)
            .ToList();
    }
}
