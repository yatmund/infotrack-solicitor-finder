namespace InfoTrack.Infrastructure.Notifications;

/// <summary>
/// Configuration for the outbound webhook notifier (bound from "Notifications:Webhook").
/// Works with Slack / Discord / generic incoming webhooks. No <see cref="Url"/> ⇒ disabled.
/// </summary>
public sealed class WebhookNotificationOptions
{
    public const string SectionName = "Notifications:Webhook";

    /// <summary>Incoming-webhook URL to POST new-solicitor alerts to. Empty disables the notifier.</summary>
    public string? Url { get; set; }
}
