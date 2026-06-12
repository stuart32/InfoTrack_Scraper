namespace InfoTrack.Core.Models;

public record Firm
{
    public required string FirmKey { get; init; }
    public required string Name { get; init; }
    public string? Website { get; init; }
    public required string FirstSeenRunId { get; init; }
    public required string LastSeenRunId { get; init; }
    public required IReadOnlyList<Branch> Branches { get; init; }

    /// <summary>Sources that reported this firm (e.g. ["solicitors.com", "thesolicitordirectory.co.uk"]).</summary>
    public required IReadOnlyList<string> Sources { get; init; }

    /// <summary>True if this firm first appeared in the current run (not seen in any prior run).</summary>
    public bool IsNew { get; init; }

    public int BranchCount => Branches.Count;
    public int TotalReviews { get; init; }
    public double? AverageRating { get; init; }
    public double LeadScore { get; init; }

    // --- Sales signals (derived; the "intelligence" layer) ---

    /// <summary>True if the firm has a website (only solicitors.com full-tier listings carry one).</summary>
    public bool HasWebsite { get; init; }

    /// <summary>True if the firm can be reached: has a website or any branch with a phone.</summary>
    public bool IsContactable { get; init; }
}
