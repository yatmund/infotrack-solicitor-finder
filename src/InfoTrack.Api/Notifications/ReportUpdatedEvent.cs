namespace InfoTrack.Api.Notifications;

/// <summary>
/// SSE payload signalling that the persisted dataset changed (e.g. the background monitor
/// completed a cycle) and connected clients should re-fetch the report.
/// </summary>
public sealed record ReportUpdatedEvent(DateTimeOffset GeneratedAt, int TotalSolicitors);
