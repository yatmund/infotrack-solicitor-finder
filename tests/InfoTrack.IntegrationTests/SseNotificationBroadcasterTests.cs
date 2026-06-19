using InfoTrack.Api.Notifications;
using InfoTrack.Core.Notifications;
using InfoTrack.Core.Solicitors;

namespace InfoTrack.IntegrationTests;

/// <summary>
/// Pure in-memory broadcaster tests — no database or web host required.
/// </summary>
public class SseNotificationBroadcasterTests
{
    private static NewSolicitorAlert SampleAlert() =>
        new(DateTimeOffset.UnixEpoch, [new Solicitor { Name = "Acme Law", Location = "London" }]);

    [Test]
    public async Task NotifyAsync_EmitsAlertEventFrame()
    {
        var broadcaster = new SseNotificationBroadcaster();
        var (_, reader) = broadcaster.Subscribe();

        await broadcaster.NotifyAsync(SampleAlert());

        var frame = await reader.ReadAsync();
        await Assert.That(frame).Contains("event: alert\n");
        await Assert.That(frame).Contains("Acme Law");
        await Assert.That(frame).EndsWith("\n\n");
    }

    [Test]
    public async Task PublishReportUpdated_EmitsReportUpdatedEventFrame()
    {
        var broadcaster = new SseNotificationBroadcaster();
        var (_, reader) = broadcaster.Subscribe();

        broadcaster.PublishReportUpdated(new ReportUpdatedEvent(DateTimeOffset.UnixEpoch, 42));

        var frame = await reader.ReadAsync();
        await Assert.That(frame).Contains("event: report-updated\n");
        await Assert.That(frame).Contains("42");
    }

    [Test]
    public async Task NotifyAsync_BuffersAlertInRecentHistory()
    {
        var broadcaster = new SseNotificationBroadcaster();

        await broadcaster.NotifyAsync(SampleAlert());

        await Assert.That(broadcaster.Recent.Count).IsEqualTo(1);
    }

    [Test]
    public async Task Unsubscribe_StopsDeliveryToThatClient()
    {
        var broadcaster = new SseNotificationBroadcaster();
        var (id, reader) = broadcaster.Subscribe();

        broadcaster.Unsubscribe(id);
        await broadcaster.NotifyAsync(SampleAlert());

        // The channel is completed, so enumeration finishes without yielding the alert.
        var received = 0;
        await foreach (var _ in reader.ReadAllAsync())
        {
            received++;
        }

        await Assert.That(received).IsEqualTo(0);
    }
}
