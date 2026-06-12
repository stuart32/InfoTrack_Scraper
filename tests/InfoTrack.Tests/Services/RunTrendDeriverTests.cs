using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Tests.Services;

public class RunTrendDeriverTests
{
    private readonly RunTrendDeriver _deriver = new();

    [Fact]
    public void Derive_AccumulatesUniqueFirmsAndCountsNewPerRun()
    {
        var runs = new List<StoredRun>
        {
            MakeRun("run-1", "Acme Law", "Beta Legal"),       // 2 new (A, B)
            MakeRun("run-2", "Beta Legal", "Gamma LLP"),       // 1 new (C); B already seen
        };

        var trend = _deriver.Derive(runs);

        Assert.Equal(2, trend.Count);
        Assert.Equal(2, trend[0].CumulativeFirms);
        Assert.Equal(2, trend[0].NewFirms);
        Assert.Equal(3, trend[1].CumulativeFirms); // A, B, C
        Assert.Equal(1, trend[1].NewFirms);        // only Gamma is new
    }

    [Fact]
    public void Derive_MatchesFirmsByNormalisedName_NotExactString()
    {
        var runs = new List<StoredRun>
        {
            MakeRun("run-1", "Owen & Co"),
            MakeRun("run-2", "Owen and Co"), // normalises to the same firm → not new
        };

        var trend = _deriver.Derive(runs);

        Assert.Equal(1, trend[1].CumulativeFirms);
        Assert.Equal(0, trend[1].NewFirms);
    }

    private static StoredRun MakeRun(string id, params string[] firmNames)
    {
        var run = new ScrapeRun
        {
            Id = id,
            StartedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow,
            Locations = new[] { "london" },
            Sources = new[] { "solicitors.com" },
        };
        var listings = firmNames.Select((name, i) => new ParsedListing
        {
            Name = name,
            ProfileSlug = $"{id}-{i}",
            Address = "1 Test St, London, AB1 2CD",
            Location = "london",
            Source = "solicitors.com",
        }).ToList();
        return new StoredRun(run, listings);
    }
}
