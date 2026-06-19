using System.Net;
using InfoTrack.Core.Persistence;
using InfoTrack.Core.Scraping;
using InfoTrack.Infrastructure.Persistence;
using InfoTrack.Infrastructure.Scraping;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace InfoTrack.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers the scraping and persistence implementations. The
    /// <see cref="Persistence.SolicitorDbContext"/> itself is registered by the host so the
    /// database provider (Aspire/Npgsql in production, Testcontainers in tests) can vary.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureSource">Optional overrides for the solicitors.com source options.</param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        Action<SolicitorsComOptions>? configureSource = null)
    {
        var optionsBuilder = services.AddOptions<SolicitorsComOptions>();
        if (configureSource is not null)
        {
            optionsBuilder.Configure(configureSource);
        }

        services.AddSingleton<ISolicitorHtmlParser, SolicitorsComHtmlParser>();
        services.AddScoped<ISolicitorRepository, SolicitorRepository>();

        // Both clients target the same host; share connection tuning and request configuration.
        services.AddHttpClient<ISolicitorPageSource, SolicitorsComPageSource>(ConfigureClient)
            .ConfigurePrimaryHttpMessageHandler(CreatePrimaryHandler);

        services.AddHttpClient<ILocationCatalog, SolicitorsComLocationCatalog>(ConfigureClient)
            .ConfigurePrimaryHttpMessageHandler(CreatePrimaryHandler);

        return services;
    }

    private static void ConfigureClient(IServiceProvider serviceProvider, HttpClient client)
    {
        var options = serviceProvider.GetRequiredService<IOptions<SolicitorsComOptions>>().Value;
        client.BaseAddress = options.BaseAddress;
        client.Timeout = options.RequestTimeout;
        client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
    }

    private static HttpMessageHandler CreatePrimaryHandler() => new SocketsHttpHandler
    {
        // Transparently request and decompress gzip/brotli — the results pages are ~120 KB
        // uncompressed, so this is a large transfer win.
        AutomaticDecompression = DecompressionMethods.All,

        // Reuse pooled connections across the many requests a full scrape makes.
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        EnableMultipleHttp2Connections = true,
    };
}
