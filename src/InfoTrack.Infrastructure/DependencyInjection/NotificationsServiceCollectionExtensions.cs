using InfoTrack.Core.Notifications;
using InfoTrack.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InfoTrack.Infrastructure.DependencyInjection;

public static class NotificationsServiceCollectionExtensions
{
    /// <summary>Registers the outbound webhook notifier (Slack / Discord / generic).</summary>
    public static IServiceCollection AddWebhookNotifications(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<WebhookNotificationOptions>(
            configuration.GetSection(WebhookNotificationOptions.SectionName));
        services.AddHttpClient(WebhookNotifier.WebhookClient);
        services.AddSingleton<INewSolicitorNotifier, WebhookNotifier>();
        return services;
    }
}
