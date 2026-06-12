namespace InfoTrack.Core.Models;

public record Branch
{
    public required string BranchKey { get; init; }
    public required string FirmKey { get; init; }

    /// <summary>The primary source that defined this branch (the one with the richest listing).</summary>
    public required string Source { get; init; }

    /// <summary>All sources that reported this branch — &gt; 1 means cross-source corroboration.</summary>
    public IReadOnlyList<string> Sources { get; init; } = Array.Empty<string>();

    public required string Location { get; init; }
    public required string Address { get; init; }
    public string? Postcode { get; init; }
    public string? Phone { get; init; }
    public double? Rating { get; init; }
    public int? ReviewCount { get; init; }
    public string? Description { get; init; }
}
