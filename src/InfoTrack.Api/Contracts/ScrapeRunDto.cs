using InfoTrack.Core.Models;

namespace InfoTrack.Api.Contracts;

// Run metadata returned to clients.
public record ScrapeRunDto(
    string Id,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<string> Locations,
    IReadOnlyList<string> Sources,
    int TotalFound,
    IReadOnlyList<ScrapeRunSegmentDto> Segments)
{
    public static ScrapeRunDto From(ScrapeRun run) => new(
        run.Id,
        run.StartedAt,
        run.CompletedAt,
        run.Locations,
        run.Sources,
        run.TotalFound,
        run.Segments.Select(ScrapeRunSegmentDto.From).ToList());
}

public record ScrapeRunSegmentDto(string Source, string Location, int Count)
{
    public static ScrapeRunSegmentDto From(ScrapeRunSegment s) => new(s.Source, s.Location, s.Count);
}
