using InfoTrack.Api.Notifications;

namespace InfoTrack.Api.Endpoints;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/notifications", (SseNotificationBroadcaster broadcaster) =>
                Results.Ok(broadcaster.Recent))
            .WithTags("Notifications")
            .WithName("GetRecentNotifications")
            .WithSummary("Returns recent 'new solicitor' alerts (so a fresh page load shows history).");

        app.MapGet("/api/notifications/stream", StreamAsync)
            .WithTags("Notifications")
            .ExcludeFromDescription();

        return app;
    }

    /// <summary>Streams new-solicitor alerts to the client as Server-Sent Events.</summary>
    private static async Task StreamAsync(
        HttpContext context,
        SseNotificationBroadcaster broadcaster,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";
        context.Response.Headers.Append("X-Accel-Buffering", "no"); // don't let proxies buffer SSE

        var (id, reader) = broadcaster.Subscribe();
        try
        {
            await context.Response.Body.FlushAsync(cancellationToken);
            await foreach (var frame in reader.ReadAllAsync(cancellationToken))
            {
                // Each frame is already a complete SSE event ("event: …\ndata: …\n\n").
                await context.Response.WriteAsync(frame, cancellationToken);
                await context.Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected — expected.
        }
        finally
        {
            broadcaster.Unsubscribe(id);
        }
    }
}
