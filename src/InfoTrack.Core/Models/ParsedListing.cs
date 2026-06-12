namespace InfoTrack.Core.Models;

public record ParsedListing
{
    public required string Name { get; init; }
    public required string ProfileSlug { get; init; }
    public required string Address { get; init; }
    public string? Postcode { get; init; }
    public string? Phone { get; init; }
    public string? Website { get; init; }
    public double? Rating { get; init; }
    public int? ReviewCount { get; init; }
    public string? Description { get; init; }
    public required string Location { get; init; }
    public required string Source { get; init; }

    /// <summary>
    /// Content hash computed from all fields. Used for change detection across runs.
    /// Null for listings from runs before content-hashing was introduced.
    /// </summary>
    public string? ContentHash { get; init; }
}
