namespace InfoTrack.Core.Notifications;

/// <summary>
/// Delivers a <see cref="NewSolicitorAlert"/> to some channel (in-app stream, webhook, …).
/// Implementations must be best-effort: a delivery failure is logged, not thrown, so it never
/// disrupts the monitoring cycle. Multiple implementations can be registered and are all invoked.
/// </summary>
public interface INewSolicitorNotifier
{
    Task NotifyAsync(NewSolicitorAlert alert, CancellationToken cancellationToken = default);
}
