using InfoTrack.Core.Scraping;
using InfoTrack.Core.SemanticSearch;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InfoTrack.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API against a Testcontainers PostgreSQL database, with the network-bound
/// page source swapped for canned HTML.
/// </summary>
public sealed class SolicitorApiFactory(string connectionString, string fixtureHtml) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:solicitors", connectionString);

        // Keep tests deterministic: the startup seeding background service is disabled, so each
        // test controls exactly what is in the database.
        builder.UseSetting("Seeding:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISolicitorPageSource>();
            services.AddSingleton<ISolicitorPageSource>(new FakeSolicitorPageSource(fixtureHtml));

            // Deterministic, network-free embeddings so vector search is testable without a model.
            services.RemoveAll<IEmbeddingGenerator>();
            services.AddSingleton<IEmbeddingGenerator, StubEmbeddingGenerator>();
        });
    }
}
