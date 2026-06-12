using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Tests.Services;

public class ListingDeriverTests
{
    private readonly ListingDeriver _deriver = new();

    [Fact]
    public void Derive_MostRecentRunWins_OnSameListingKey()
    {
        var run1 = MakeRun("run-1", Listing("acme", phone: "111"));
        var run2 = MakeRun("run-2", Listing("acme", phone: "222"));

        var listings = _deriver.Derive(new[] { run1, run2 });

        var acme = Assert.Single(listings); // same key collapses to one row
        Assert.Equal("222", acme.Phone);  // the later run wins
    }

    [Fact]
    public void Derive_AccumulatesAcrossRuns_DropsNothing()
    {
        // 'acme' appears only in run-1; 'beta' only in run-2 (the random-sampling coverage gap).
        var run1 = MakeRun("run-1", Listing("acme"));
        var run2 = MakeRun("run-2", Listing("beta"));

        var listings = _deriver.Derive(new[] { run1, run2 });

        Assert.Equal(2, listings.Count); // acme is NOT dropped despite being absent from run-2
        Assert.Contains(listings, l => l.ProfileSlug == "acme");
        Assert.Contains(listings, l => l.ProfileSlug == "beta");
    }

    [Fact]
    public void Derive_KeysOnSourcePlusSlugPlusLocation()
    {
        // Same slug + location from two sources are distinct listings (key includes source).
        var run = MakeRun("run-1",
            Listing("acme", source: "solicitors.com"),
            Listing("acme", source: "thesolicitordirectory.co.uk"));

        var listings = _deriver.Derive(new[] { run });

        Assert.Equal(2, listings.Count);
    }

    private static ParsedListing Listing(
        string slug, string source = "solicitors.com", string location = "london", string? phone = null) =>
        new()
        {
            Name = slug,
            ProfileSlug = slug,
            Address = "1 Test St, London, AB1 2CD",
            Location = location,
            Source = source,
            Phone = phone,
        };

    private static StoredRun MakeRun(string id, params ParsedListing[] listings) =>
        new(new ScrapeRun
        {
            Id = id,
            StartedAt = DateTimeOffset.UtcNow,
            CompletedAt = DateTimeOffset.UtcNow,
            Locations = new[] { "london" },
            Sources = new[] { "solicitors.com" },
        }, listings);
}
