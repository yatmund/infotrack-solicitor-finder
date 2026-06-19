using InfoTrack.Core.Reporting;
using InfoTrack.Core.Scraping;
using InfoTrack.Core.Search;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InfoTrack.Core.DependencyInjection;

public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers the domain services: the report builder, the channel-based location scraper,
    /// and the search orchestrator. The page source, HTML parser, and persistence
    /// implementations are supplied by the infrastructure layer.
    /// </summary>
    public static IServiceCollection AddSolicitorCore(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<ScrapeOptions>();
        services.AddSingleton<IReportBuilder, ReportBuilder>();
        services.AddScoped<ILocationScraper, ChannelLocationScraper>();
        services.AddScoped<ISolicitorSearchService, SolicitorSearchService>();
        return services;
    }
}
