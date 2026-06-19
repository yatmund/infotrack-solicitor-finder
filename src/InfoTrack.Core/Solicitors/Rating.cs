namespace InfoTrack.Core.Solicitors;

/// <summary>
/// A solicitor's aggregate review score, as advertised on the listing.
/// </summary>
/// <param name="Stars">Average star rating in the range 0–5.</param>
/// <param name="ReviewCount">Number of reviews the rating is derived from.</param>
public readonly record struct Rating(double Stars, int ReviewCount)
{
    /// <summary>True when the rating is backed by at least one review.</summary>
    public bool HasReviews => ReviewCount > 0;
}
