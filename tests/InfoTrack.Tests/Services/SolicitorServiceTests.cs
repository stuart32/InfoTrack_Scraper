using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Repositories;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Tests.Services;

/// <summary>
/// Read-side behaviour: the derived view is the cumulative union of all runs, not just the
/// latest run. solicitors.com randomly samples listings each run, so accumulating across runs
/// is what builds full coverage over time — and a firm must never be dropped just because it
/// was absent from a later sample.
/// </summary>
public class SolicitorServiceTests
{
    private static SolicitorService CreateRepository(out InMemoryRunRepository store)
    {
        store = new InMemoryRunRepository();
        var firmRepository = new DerivedFirmRepository(store, new ListingDeriver(), new FirmDeriver());
        return new SolicitorService(store, firmRepository, new ReportDeriver(), new RunTrendDeriver());
    }

    [Fact]
    public async Task GetFirms_UnionsListingsAcrossRuns()
    {
        var repo = CreateRepository(out var store);

        // Two runs with completely disjoint samples
        await store.SaveRunAsync(MakeRun("run-1"), new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
        });
        await store.SaveRunAsync(MakeRun("run-2"), new List<ParsedListing>
        {
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        });

        var result = await repo.GetFirmsAsync();

        Assert.NotNull(result);
        var names = result!.Firms.Select(f => f.Name).ToHashSet();
        // Both firms appear, even though neither run contained both
        Assert.Contains("Firm A", names);
        Assert.Contains("Firm B", names);
        Assert.Equal(2, result.Firms.Count);
    }

    [Fact]
    public async Task GetFirms_FirmAbsentFromLatestRun_StillAppears()
    {
        var repo = CreateRepository(out var store);

        await store.SaveRunAsync(MakeRun("run-1"), new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        });
        // Latest run only re-sampled firm-a; firm-b rotated out
        await store.SaveRunAsync(MakeRun("run-2"), new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
        });

        var result = await repo.GetFirmsAsync();

        // firm-b is NOT removed from the view despite being absent from the latest sample
        Assert.Contains(result!.Firms, f => f.Name == "Firm B");
    }

    [Fact]
    public async Task GetFirms_SameListingUpdatedAcrossRuns_LatestValueWins()
    {
        var repo = CreateRepository(out var store);

        // Same firm (same key) seen twice with a DIFFERENT review count.
        // run-1 had 50 reviews; the latest run-2 reports 20. The cumulative view collapses to
        // the most-recent version, so the firm should show 20 — not the stale (higher) 50.
        await store.SaveRunAsync(MakeRun("run-1"), new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london", rating: 4.0, reviewCount: 50),
        });
        await store.SaveRunAsync(MakeRun("run-2"), new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london", rating: 4.0, reviewCount: 20),
        });

        var result = await repo.GetFirmsAsync();

        var firmA = Assert.Single(result!.Firms);
        Assert.Equal(20, firmA.TotalReviews);
    }

    private static ScrapeRun MakeRun(string id) => new()
    {
        Id = id,
        StartedAt = DateTimeOffset.UtcNow,
        CompletedAt = DateTimeOffset.UtcNow,
        Locations = new[] { "london" },
        Sources = new[] { "solicitors.com" }
    };

    private static ParsedListing MakeListing(
        string slug, string name, string postcode, string location,
        double? rating = null, int? reviewCount = null,
        string tier = "basic", string source = "solicitors.com")
    {
        return new ParsedListing
        {
            Name = name,
            ProfileSlug = slug,
            Address = $"123 Test Street, {location}, {postcode}",
            Postcode = postcode,
            Phone = "020 1234 5678",
            Rating = rating,
            ReviewCount = reviewCount,
            Location = location,
            Source = source
        };
    }
}
