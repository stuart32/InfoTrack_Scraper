namespace InfoTrack.Core.Services;

public static class LeadScorer
{
    /// <summary>
    /// Branch count is the base signal (bigger firm = bigger deal).
    /// Rating and reviews are optional multipliers — a firm with no reviews
    /// still scores on branch count alone (could be new to the site).
    /// </summary>
    public static double Compute(double? rating, int totalReviews, int branchCount)
    {
        var ratingFactor = rating ?? 1.0;                  // no rating → neutral (1×)
        var reviewFactor = 1.0 + Math.Log(1 + totalReviews); // no reviews → 1.0 (neutral)
        return ratingFactor * reviewFactor * branchCount;
    }
}
