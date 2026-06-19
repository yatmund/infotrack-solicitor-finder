using System.Net.Http.Json;
using InfoTrack.Core.Notifications;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InfoTrack.Infrastructure.Notifications;

/// <summary>
/// Posts new-solicitor alerts to a configurable incoming webhook (Slack / Discord / generic).
/// Best-effort: no-ops when unconfigured and never throws out of <see cref="NotifyAsync"/>.
/// </summary>
public sealed partial class WebhookNotifier(
    IHttpClientFactory httpClientFactory,
    IOptions<WebhookNotificationOptions> options,
    ILogger<WebhookNotifier> logger) : INewSolicitorNotifier
{
    internal const string WebhookClient = "new-solicitor-webhook";
    private const int MaxListed = 10;

    private readonly WebhookNotificationOptions _options = options.Value;

    public async Task NotifyAsync(NewSolicitorAlert alert, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Url) || alert.NewSolicitors.Count == 0)
        {
            return;
        }

        var message = BuildMessage(alert);
        var payload = new
        {
            text = message,    // Slack incoming webhooks
            content = message, // Discord webhooks
            detectedAt = alert.DetectedAt,
            newSolicitors = alert.NewSolicitors.Select(s => new
            {
                s.Name,
                s.Location,
                s.Website,
                s.PhoneNumber,
            }),
        };

        try
        {
            var client = httpClientFactory.CreateClient(WebhookClient);
            using var response = await client.PostAsJsonAsync(_options.Url, payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                Log.Rejected(logger, (int)response.StatusCode);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.Failed(logger, ex.Message);
        }
    }

    private static string BuildMessage(NewSolicitorAlert alert)
    {
        var listed = string.Join(
            ", ",
            alert.NewSolicitors.Take(MaxListed).Select(s => $"{s.Name} ({s.Location})"));
        var overflow = alert.NewSolicitors.Count > MaxListed
            ? $" and {alert.NewSolicitors.Count - MaxListed} more"
            : string.Empty;

        return $"🆕 {alert.NewSolicitors.Count} new conveyancing solicitor(s): {listed}{overflow}";
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook notification rejected with status {StatusCode}.")]
        public static partial void Rejected(ILogger logger, int statusCode);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Webhook notification failed: {Reason}")]
        public static partial void Failed(ILogger logger, string reason);
    }
}
