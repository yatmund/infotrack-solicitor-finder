using InfoTrack.Infrastructure.SemanticSearch;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace InfoTrack.UnitTests.SemanticSearch;

public class OnnxEmbeddingGeneratorTests
{
    [Test]
    public async Task EmbedAsync_WhenModelMissingAndDownloadsDisabled_DegradesGracefully()
    {
        var cacheDirectory = Path.Combine(Path.GetTempPath(), "onnx-test-" + Guid.NewGuid().ToString("N"));
        var options = Options.Create(new OnnxEmbeddingOptions
        {
            AllowDownload = false,
            CacheDirectory = cacheDirectory,
        });

        using var generator = new OnnxEmbeddingGenerator(
            options,
            new StubHttpClientFactory(),
            NullLogger<OnnxEmbeddingGenerator>.Instance);

        var threw = false;
        try
        {
            await generator.EmbedAsync("hello world");
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        await Assert.That(threw).IsTrue();
        await Assert.That(generator.IsAvailable).IsFalse();
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
