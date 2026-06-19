using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using InfoTrack.Core.Diagnostics;
using InfoTrack.Core.Solicitors;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InfoTrack.Core.Scraping;

/// <summary>
/// A producer/consumer scraper built on <see cref="Channel{T}"/>: locations are written to a
/// channel and drained by a bounded pool of worker tasks. This caps concurrent outbound
/// requests (unlike an unbounded Task.WhenAll) and isolates per-location failures.
/// </summary>
public sealed partial class ChannelLocationScraper(
    ISolicitorPageSource pageSource,
    ISolicitorHtmlParser parser,
    IOptions<ScrapeOptions> options,
    ILogger<ChannelLocationScraper> logger) : ILocationScraper
{
    public async Task<IReadOnlyList<Solicitor>> ScrapeAsync(
        IReadOnlyList<string> locations,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(locations);
        if (locations.Count == 0)
        {
            return [];
        }

        var channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleWriter = true });
        var results = new ConcurrentBag<Solicitor>();

        // Producer: enqueue every location, then signal completion.
        foreach (var location in locations)
        {
            channel.Writer.TryWrite(location);
        }

        channel.Writer.Complete();

        // Consumers: a bounded pool drains the channel concurrently.
        var workerCount = Math.Clamp(options.Value.MaxDegreeOfParallelism, 1, locations.Count);
        var workers = new Task[workerCount];
        for (var i = 0; i < workerCount; i++)
        {
            workers[i] = ConsumeAsync(channel.Reader, results, cancellationToken);
        }

        await Task.WhenAll(workers);

        return [.. results];
    }

    private async Task ConsumeAsync(
        ChannelReader<string> reader,
        ConcurrentBag<Solicitor> sink,
        CancellationToken cancellationToken)
    {
        await foreach (var location in reader.ReadAllAsync(cancellationToken))
        {
            using var activity = InfoTrackDiagnostics.ActivitySource.StartActivity("scrape-location");
            activity?.SetTag("search.location", location);

            try
            {
                var html = await pageSource.FetchResultsHtmlAsync(location, cancellationToken);
                var parsed = parser.Parse(html, location);

                foreach (var solicitor in parsed)
                {
                    sink.Add(solicitor);
                }

                activity?.SetTag("search.location_result_count", parsed.Count);
                Log.LocationScraped(logger, location, parsed.Count);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // One failing location must not sink the whole run.
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                Log.LocationFailed(logger, ex, location);
            }
        }
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information, Message = "Scraped {ResultCount} solicitor(s) for {Location}")]
        public static partial void LocationScraped(ILogger logger, string location, int resultCount);

        [LoggerMessage(Level = LogLevel.Warning,
            Message = "Failed to scrape location {Location}; continuing with remaining locations")]
        public static partial void LocationFailed(ILogger logger, Exception exception, string location);
    }
}
