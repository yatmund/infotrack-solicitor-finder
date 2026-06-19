using System.Diagnostics;

namespace InfoTrack.Core.Diagnostics;

/// <summary>
/// Shared diagnostic primitives. The <see cref="ActivitySource"/> name is registered
/// with OpenTelemetry tracing in the API host so scrape/parse spans are exported.
/// </summary>
public static class InfoTrackDiagnostics
{
    public const string ActivitySourceName = "InfoTrack.SolicitorFinder";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}
