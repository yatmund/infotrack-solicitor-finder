using InfoTrack.Core.Solicitors;

namespace InfoTrack.Core.Notifications;

/// <summary>
/// Raised when a monitoring cycle detects solicitors that weren't present in the previous run.
/// </summary>
/// <param name="DetectedAt">When the cycle that found these firms completed.</param>
/// <param name="NewSolicitors">The newly-appearing firms.</param>
public sealed record NewSolicitorAlert(
    DateTimeOffset DetectedAt,
    IReadOnlyList<Solicitor> NewSolicitors);
