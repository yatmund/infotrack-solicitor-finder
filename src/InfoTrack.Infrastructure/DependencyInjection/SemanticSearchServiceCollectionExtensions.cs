using InfoTrack.Core.SemanticSearch;
using InfoTrack.Infrastructure.SemanticSearch;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InfoTrack.Infrastructure.DependencyInjection;

public static class SemanticSearchServiceCollectionExtensions
{
    /// <summary>
    /// Registers the local semantic-search stack: the ONNX embedding generator, the pgvector
    /// search, and the backfill indexer, plus the model-download HTTP client.
    /// </summary>
    public static IServiceCollection AddSemanticSearch(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SemanticSearchOptions>(
            configuration.GetSection(SemanticSearchOptions.SectionName));
        services.Configure<OnnxEmbeddingOptions>(
            configuration.GetSection(OnnxEmbeddingOptions.SectionName));

        // Singleton: holds the loaded ONNX session + tokenizer for the process lifetime.
        services.AddSingleton<IEmbeddingGenerator, OnnxEmbeddingGenerator>();
        services.AddScoped<ISemanticSearch, PgVectorSemanticSearch>();
        services.AddScoped<ISemanticIndexer, SemanticIndexer>();

        // One-off model/vocab downloads: large files, so allow a generous timeout.
        services.AddHttpClient(
            OnnxEmbeddingGenerator.EmbeddingDownloadClient,
            client => client.Timeout = TimeSpan.FromMinutes(10));

        return services;
    }
}
