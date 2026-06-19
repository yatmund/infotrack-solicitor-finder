using InfoTrack.Core.Scraping;

namespace InfoTrack.IntegrationTests.Infrastructure;

/// <summary>
/// Test double for <see cref="ISolicitorPageSource"/> that returns canned HTML, so the API
/// pipeline can be exercised end-to-end without hitting the network.
/// </summary>
internal sealed class FakeSolicitorPageSource(string html) : ISolicitorPageSource
{
    public Task<string> FetchResultsHtmlAsync(string location, CancellationToken cancellationToken = default) =>
        Task.FromResult(html);
}
