using System.Net;
using System.Text.RegularExpressions;

namespace InfoTrack.Infrastructure.Scraping;

/// <summary>
/// Minimal, dependency-free HTML scanning primitives. These are deliberately small,
/// single-purpose string operations rather than a general HTML parser — the goal is to
/// show explicit, testable extraction logic over the known results-page structure.
/// </summary>
internal static partial class Html
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// Returns the text between the first <paramref name="open"/> token at or after
    /// <paramref name="from"/> and the following <paramref name="close"/> token, or null
    /// if the pair is not found.
    /// </summary>
    public static string? Between(string source, string open, string close, int from = 0)
    {
        var start = source.IndexOf(open, from, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += open.Length;
        var end = source.IndexOf(close, start, StringComparison.Ordinal);
        return end < 0 ? null : source[start..end];
    }

    /// <summary>Returns the index just after <paramref name="token"/>, or -1.</summary>
    public static int IndexAfter(string source, string token, int from = 0)
    {
        var i = source.IndexOf(token, from, StringComparison.Ordinal);
        return i < 0 ? -1 : i + token.Length;
    }

    /// <summary>
    /// Reads the value of an <c>attr="value"</c> pair occurring at or after
    /// <paramref name="from"/>. Returns null when the attribute is absent.
    /// </summary>
    public static string? AttributeValue(string source, string attribute, int from = 0)
    {
        var marker = attribute + "=\"";
        var start = IndexAfter(source, marker, from);
        if (start < 0)
        {
            return null;
        }

        var end = source.IndexOf('"', start);
        return end < 0 ? null : source[start..end];
    }

    /// <summary>
    /// Reads the value of the last <c>href="value"</c> appearing before
    /// <paramref name="before"/>. Used to associate a link with trailing marker text.
    /// </summary>
    public static string? HrefEndingBefore(string source, int before)
    {
        const string marker = "href=\"";
        var open = source.LastIndexOf(marker, Math.Min(before, source.Length - 1), StringComparison.Ordinal);
        if (open < 0)
        {
            return null;
        }

        var start = open + marker.Length;
        var end = source.IndexOf('"', start);
        return end < 0 || end > before ? null : source[start..end];
    }

    /// <summary>Counts non-overlapping occurrences of <paramref name="token"/>.</summary>
    public static int Count(string source, string token)
    {
        var count = 0;
        var i = source.IndexOf(token, StringComparison.Ordinal);
        while (i >= 0)
        {
            count++;
            i = source.IndexOf(token, i + token.Length, StringComparison.Ordinal);
        }

        return count;
    }

    /// <summary>HTML-decodes entities and collapses runs of whitespace to a single space.</summary>
    public static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var decoded = WebUtility.HtmlDecode(value);
        var collapsed = WhitespaceRegex().Replace(decoded, " ").Trim();
        return collapsed.Length == 0 ? null : collapsed;
    }

    /// <summary>
    /// Finds the index of the matching <c>&lt;/div&gt;</c> for the <c>&lt;div&gt;</c> that
    /// begins at <paramref name="openDivStart"/>, accounting for nested divs. Returns the
    /// length of the source when the document is truncated.
    /// </summary>
    public static int MatchingDivEnd(string source, int openDivStart)
    {
        var depth = 0;
        var i = openDivStart;

        while (i < source.Length)
        {
            var lt = source.IndexOf('<', i);
            if (lt < 0)
            {
                break;
            }

            if (IsTag(source, lt, "<div"))
            {
                depth++;
                i = lt + 4;
            }
            else if (IsTag(source, lt, "</div"))
            {
                depth--;
                if (depth == 0)
                {
                    return lt;
                }

                i = lt + 5;
            }
            else
            {
                i = lt + 1;
            }
        }

        return source.Length;
    }

    /// <summary>
    /// True when <paramref name="tag"/> begins at <paramref name="at"/> and is followed by a
    /// tag delimiter (so "&lt;div" matches "&lt;div " and "&lt;div&gt;" but not "&lt;divider").
    /// </summary>
    private static bool IsTag(string source, int at, string tag)
    {
        if (!source.AsSpan(at).StartsWith(tag, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var nextIndex = at + tag.Length;
        if (nextIndex >= source.Length)
        {
            return true;
        }

        var next = source[nextIndex];
        return next is ' ' or '>' or '\t' or '\r' or '\n' or '/';
    }
}
