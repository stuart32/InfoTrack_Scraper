namespace InfoTrack.Core.Models;

// Aggregate insight figures derived from the firm list.
public record ProspectReport
{
    public int TotalFirms { get; init; }
    public int NewThisRun { get; init; }
    public int ContactableCount { get; init; }
    public int MultiSourceCount { get; init; }

    public IReadOnlyList<CityDensity> CityDensity { get; init; } = Array.Empty<CityDensity>();
    public IReadOnlyList<RatingBucket> RatingDistribution { get; init; } = Array.Empty<RatingBucket>();
    public IReadOnlyList<SourceCount> SourceBreakdown { get; init; } = Array.Empty<SourceCount>();
}

/// <summary>Per-city market density + the most-reviewed firm there.</summary>
public record CityDensity(string City, int FirmCount, string? MostReviewedFirm, int MostReviewedCount);

/// <summary>A rating band and how many firms fall in it.</summary>
public record RatingBucket(string Label, int Count);

/// <summary>How many firms each source contributed.</summary>
public record SourceCount(string Source, int FirmCount);
