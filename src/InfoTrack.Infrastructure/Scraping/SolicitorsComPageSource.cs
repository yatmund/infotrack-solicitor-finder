using InfoTrack.Core.Scraping;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InfoTrack.Infrastructure.Scraping;

/// <summary>
/// Fetches conveyancing results pages over HTTP.
///
/// The site's search form POSTs to <c>/prepare-search.asp</c> and 302-redirects to a clean,
/// cacheable URL of the form <c>{area}+{location}.html</c>. We resolve that URL directly,
/// avoiding the redirect round-trip.
/// </summary>
public sealed partial class SolicitorsComPageSource(
    HttpClient httpClient,
    IOptions<SolicitorsComOptions> options,
    ILogger<SolicitorsComPageSource> logger) : ISolicitorPageSource
{
    private readonly SolicitorsComOptions _options = options.Value;

    public async Task<string> FetchResultsHtmlAsync(string location, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(location);

        var relativeUrl = BuildResultsPath(location);
        Log.Fetching(logger, location, relativeUrl);

        using var response = await httpClient.GetAsync(relativeUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Builds the results path for a location, mirroring the site's own URL scheme:
    /// lower-cased and with spaces replaced by '+'. E.g. "Greater London" → "conveyancing+greater+london.html".
    /// </summary>
    internal string BuildResultsPath(string location)
    {
        var slug = location.Trim().ToLowerInvariant().Replace(' ', '+');
        return $"{_options.AreaOfLaw}+{slug}.html";
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Debug, Message = "Fetching results for {Location} from {RelativeUrl}")]
        public static partial void Fetching(ILogger logger, string location, string relativeUrl);
    }
}
