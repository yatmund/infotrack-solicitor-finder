using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using InfoTrack.Core.Notifications;

namespace InfoTrack.Api.Notifications;

/// <summary>
/// In-memory fan-out of <see cref="NewSolicitorAlert"/>s to connected Server-Sent Events clients,
/// plus a small buffer of recent alerts so a page load can show history. Registered as a singleton
/// and also as an <see cref="INewSolicitorNotifier"/> so the seeder can publish to it.
/// </summary>
public sealed class SseNotificationBroadcaster : INewSolicitorNotifier
{
    private const int RecentCapacity = 20;
    private const int PerClientBuffer = 50;

    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<Guid, Channel<string>> _subscribers = new();
    private readonly Lock _recentLock = new();
    private readonly Queue<NewSolicitorAlert> _recent = new();

    /// <summary>The most recent alerts, newest last.</summary>
    public IReadOnlyList<NewSolicitorAlert> Recent
    {
        get
        {
            lock (_recentLock)
            {
                return [.. _recent];
            }
        }
    }

    public Task NotifyAsync(NewSolicitorAlert alert, CancellationToken cancellationToken = default)
    {
        lock (_recentLock)
        {
            _recent.Enqueue(alert);
            while (_recent.Count > RecentCapacity)
            {
                _recent.Dequeue();
            }
        }

        var json = JsonSerializer.Serialize(alert, SerializerOptions);
        foreach (var channel in _subscribers.Values)
        {
            channel.Writer.TryWrite(json);
        }

        return Task.CompletedTask;
    }

    /// <summary>Registers a new SSE client and returns its id and a reader of serialized alerts.</summary>
    public (Guid Id, ChannelReader<string> Reader) Subscribe()
    {
        var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(PerClientBuffer)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
        });

        var id = Guid.NewGuid();
        _subscribers[id] = channel;
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        if (_subscribers.TryRemove(id, out var channel))
        {
            channel.Writer.TryComplete();
        }
    }
}
