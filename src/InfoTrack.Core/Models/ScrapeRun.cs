namespace InfoTrack.Core.Models;

public record ScrapeRun
{
    public required string Id { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; set; }
    public required string[] Locations { get; init; }
    public required string[] Sources { get; init; }
    public int TotalFound { get; set; }

    /// <summary>Listings not seen in the prior run.</summary>
    public int AddedCount { get; set; }
    /// <summary>Listings with same key but different content hash.</summary>
    public int ChangedCount { get; set; }
    /// <summary>Listings in prior run no longer found.</summary>
    public int RemovedCount { get; set; }
    /// <summary>Listings identical to prior run (same content hash).</summary>
    public int UnchangedCount { get; set; }

    public List<ScrapeRunSegment> Segments { get; init; } = new();
}

public record ScrapeRunSegment
{
    public required string Source { get; init; }
    public required string Location { get; init; }
    public int Count { get; init; }
    public TimeSpan Duration { get; init; }
    public string? Error { get; init; }
}
