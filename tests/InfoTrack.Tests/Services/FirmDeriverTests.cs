using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Adapters;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Tests.Services;

public class FirmDeriverTests
{
    private readonly FirmDeriver _deriver = new();
    private readonly SolicitorsComAdapter _adapter = new(TestSites.SolicitorsCom);

    private ScrapeRun MakeRun(string[] locations) => new()
    {
        Id = "test-run",
        StartedAt = DateTimeOffset.UtcNow,
        Locations = locations,
        Sources = new[] { "solicitors.com" }
    };

    [Fact]
    public void Derive_London_GroupsAmphLettLissimoreIntoOneFirm()
    {
        var html = FixtureHelper.LoadFixture("london");
        var listings = _adapter.Parse(html, "london").Listings;
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);

        var amphlett = firms.Single(f => f.FirmKey == "amphlett-lissimore");
        Assert.Equal("Amphlett Lissimore", amphlett.Name);
        Assert.Equal(5, amphlett.BranchCount);
        Assert.NotNull(amphlett.Website);
    }

    [Fact]
    public void Derive_London_UniqueSlugCount()
    {
        var html = FixtureHelper.LoadFixture("london");
        var listings = _adapter.Parse(html, "london").Listings;
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);
        Assert.Equal(67, firms.Count);
    }

    [Fact]
    public void Derive_MultipleCities_AggregatesCrossCityFirms()
    {
        var allListings = new List<ParsedListing>();
        var cities = new[] { "london", "birmingham", "leeds", "manchester", "sheffield", "bradford", "liverpool", "bristol" };

        foreach (var city in cities)
        {
            var html = FixtureHelper.LoadFixture(city);
            allListings.AddRange(_adapter.Parse(html, city).Listings);
        }

        var run = MakeRun(cities);
        var firms = _deriver.Derive(allListings, run);

        // QualitySolicitors franchise has no postcode — all 8 cities dedup to one branch
        var qs = firms.FirstOrDefault(f => f.FirmKey == "qualitysolicitors");
        Assert.NotNull(qs);
        Assert.Equal(1, qs.BranchCount);

        // Duncan Lewis has real branches with postcodes across 6 cities
        var dl = firms.FirstOrDefault(f => f.FirmKey == "duncan-lewis-solicitors");
        Assert.NotNull(dl);
        Assert.True(dl.BranchCount >= 2);
    }

    [Fact]
    public void Derive_DeduplicatesByBranchKey()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("test-firm", "Test Firm", "TE1 1ST", "london"),
            MakeListing("test-firm", "Test Firm", "TE1 1ST", "london"),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);
        Assert.Single(firms);
        Assert.Single(firms[0].Branches);
    }

    [Fact]
    public void Derive_FirmWithNoRating_StillScoresOnBranches()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("no-rating", "No Rating Firm", "AB1 2CD", "london", rating: null, reviewCount: null),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);
        // No rating (→ 1.0), no reviews (→ 1.0), 1 branch → score = 1.0
        Assert.True(firms[0].LeadScore > 0);
        Assert.Equal(1.0, firms[0].LeadScore, precision: 2);
    }

    [Fact]
    public void Derive_SortedByLeadScoreDescending()
    {
        var html = FixtureHelper.LoadFixture("london");
        var listings = _adapter.Parse(html, "london").Listings;
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);

        for (int i = 1; i < firms.Count; i++)
        {
            Assert.True(firms[i - 1].LeadScore >= firms[i].LeadScore,
                $"{firms[i - 1].Name} ({firms[i - 1].LeadScore:F2}) should rank >= {firms[i].Name} ({firms[i].LeadScore:F2})");
        }
    }

    [Fact]
    public void Derive_FilterByLocation()
    {
        var allListings = new List<ParsedListing>();
        foreach (var city in new[] { "london", "birmingham" })
        {
            var html = FixtureHelper.LoadFixture(city);
            allListings.AddRange(_adapter.Parse(html, city).Listings);
        }
        var run = MakeRun(new[] { "london", "birmingham" });

        var londonOnly = _deriver.Derive(allListings, run, new[] { "london" });
        var allCities = _deriver.Derive(allListings, run);

        Assert.True(londonOnly.Count < allCities.Count);
        Assert.All(londonOnly, f =>
            Assert.All(f.Branches, b => Assert.Equal("london", b.Location)));
    }

    [Fact]
    public void Derive_WebsiteFromFullTierBranch()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("has-web", "Has Website Firm", "AB1 2CD", "london", tier: "basic"),
            MakeListing("has-web", "Has Website Firm", "EF3 4GH", "london", tier: "full", website: "http://example.com"),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);
        Assert.Equal("http://example.com", firms[0].Website);
    }

    // --- Cross-source merge tests ---

    [Fact]
    public void Derive_CrossSource_MergesByNormalisedName()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("acme-solicitors", "Acme Solicitors", "AB1 2CD", "london", source: "solicitors.com"),
            MakeListing("acme-solicitors-ltd", "Acme Solicitors Ltd", "AB1 2CD", "london", source: "thesolicitordirectory.co.uk"),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);

        // Both normalise to "acme" → one firm
        Assert.Single(firms);
        Assert.Contains("solicitors.com", firms[0].Sources);
        Assert.Contains("thesolicitordirectory.co.uk", firms[0].Sources);
    }

    [Fact]
    public void Derive_CrossSource_DifferentFirmsStaySeparate()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("alpha-law", "Alpha Law", "AB1 2CD", "london", source: "solicitors.com"),
            MakeListing("beta-legal", "Beta Legal", "EF3 4GH", "london", source: "thesolicitordirectory.co.uk"),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);
        Assert.Equal(2, firms.Count);
    }

    [Fact]
    public void Derive_CrossSource_PostcodelessDuplicateSuppressed()
    {
        // solicitors.com has a real address+postcode; TSD has just the firm name as address
        var listings = new List<ParsedListing>
        {
            MakeListing("rwk-goodman", "RWK Goodman", "BS1 4AU", "bristol",
                source: "solicitors.com"),
            new ParsedListing
            {
                Name = "RWK Goodman",
                ProfileSlug = "rwk-goodman-solicitors",
                Address = "RWK Goodman",
                Postcode = null,  // TSD listing with no postcode
                Phone = null,
                Website = null,
                Rating = null,
                ReviewCount = null,
                Location = "bristol",
                Source = "thesolicitordirectory.co.uk"
            }
        };
        var run = MakeRun(new[] { "bristol" });

        var firms = _deriver.Derive(listings, run);

        Assert.Single(firms);
        // The postcode-less TSD duplicate should be suppressed into a single branch...
        Assert.Single(firms[0].Branches);
        Assert.Equal("BS1 4AU", firms[0].Branches[0].Postcode);
        Assert.Equal("solicitors.com", firms[0].Branches[0].Source);
        // ...but its source is credited as corroboration (found on both sources).
        Assert.Contains("solicitors.com", firms[0].Branches[0].Sources);
        Assert.Contains("thesolicitordirectory.co.uk", firms[0].Branches[0].Sources);
    }

    [Fact]
    public void Derive_CrossSource_SamePostcodeFromBothSources_RecordsBothOnBranch()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("acme", "Acme Law", "AB1 2CD", "london", source: "solicitors.com"),
            MakeListing("acme", "Acme Law", "AB1 2CD", "london", source: "thesolicitordirectory.co.uk"),
        };

        var firms = _deriver.Derive(listings, MakeRun(new[] { "london" }));

        var branch = Assert.Single(firms[0].Branches);
        Assert.Equal(2, branch.Sources.Count);
        Assert.Contains("solicitors.com", branch.Sources);
        Assert.Contains("thesolicitordirectory.co.uk", branch.Sources);
    }

    [Fact]
    public void Derive_CrossSource_PostcodelessKeptWhenNoBetterData()
    {
        // Only TSD has this firm — no postcoded branch exists, so keep the postcode-less one
        var listings = new List<ParsedListing>
        {
            new ParsedListing
            {
                Name = "TSD Only Firm",
                ProfileSlug = "tsd-only-firm",
                Address = "TSD Only Firm",
                Postcode = null,
                Phone = null,
                Website = null,
                Rating = null,
                ReviewCount = null,
                Location = "bristol",
                Source = "thesolicitordirectory.co.uk"
            }
        };
        var run = MakeRun(new[] { "bristol" });

        var firms = _deriver.Derive(listings, run);

        Assert.Single(firms);
        Assert.Single(firms[0].Branches);
    }

    [Fact]
    public void Derive_CrossSource_DifferentCitiesNotSuppressed()
    {
        // Same firm in two cities — even though one has no postcode, they're different cities
        var listings = new List<ParsedListing>
        {
            MakeListing("multi-city", "Multi City Firm", "BS1 4AU", "bristol",
                source: "solicitors.com"),
            new ParsedListing
            {
                Name = "Multi City Firm",
                ProfileSlug = "multi-city-firm",
                Address = "Multi City Firm",
                Postcode = null,
                Phone = null,
                Website = null,
                Rating = null,
                ReviewCount = null,
                Location = "london",  // different city!
                Source = "thesolicitordirectory.co.uk"
            }
        };
        var run = MakeRun(new[] { "bristol", "london" });

        var firms = _deriver.Derive(listings, run);

        Assert.Single(firms);
        Assert.Equal(2, firms[0].BranchCount); // two different cities = two branches
    }

    [Fact]
    public void Derive_CrossSource_BranchesFromBothSourcesMerge()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london", source: "solicitors.com", website: "http://firma.com"),
            MakeListing("firm-a-ltd", "Firm A Ltd", "EF3 4GH", "birmingham", source: "thesolicitordirectory.co.uk"),
        };
        var run = MakeRun(new[] { "london", "birmingham" });

        var firms = _deriver.Derive(listings, run);

        Assert.Single(firms);
        Assert.Equal(2, firms[0].BranchCount);
        Assert.Equal("http://firma.com", firms[0].Website);
    }

    // --- NEW detection tests ---

    [Fact]
    public void Derive_FirstRun_NoFirmsAreNew()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
        };
        var run = MakeRun(new[] { "london" });

        // No prior listings → first run, nothing to compare
        var firms = _deriver.Derive(listings, run, priorListings: null);
        Assert.False(firms[0].IsNew);
    }

    [Fact]
    public void Derive_SecondRun_NewFirmFlagged()
    {
        var priorListings = new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
        };
        var currentListings = new List<ParsedListing>
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(currentListings, run, priorListings: priorListings);

        var firmA = firms.First(f => f.Name == "Firm A");
        var firmB = firms.First(f => f.Name == "Firm B");
        Assert.False(firmA.IsNew);
        Assert.True(firmB.IsNew);
    }

    [Fact]
    public void Derive_Sources_TrackMultipleSources()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("test-slug", "Test Firm", "AB1 2CD", "london", source: "solicitors.com"),
        };
        var run = MakeRun(new[] { "london" });

        var firms = _deriver.Derive(listings, run);
        Assert.Single(firms[0].Sources);
        Assert.Equal("solicitors.com", firms[0].Sources[0]);
    }

    // --- Sales signal tests ---

    [Fact]
    public void Derive_HasWebsite_And_Contactable_FromBranchData()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("big-firm", "Big Firm", "AB1 2CD", "london",
                tier: "full", website: "http://big.example"),
        };
        var firm = _deriver.Derive(listings, MakeRun(new[] { "london" }))[0];

        Assert.True(firm.HasWebsite);
        Assert.True(firm.IsContactable);
    }

    [Fact]
    public void Derive_IsContactable_FalseWhenNoPhoneNoWebsite()
    {
        var listings = new List<ParsedListing>
        {
            MakeListing("unreachable", "Unreachable Firm", "AB1 2CD", "london",
                tier: "standard", phone: null, website: null,
                source: "thesolicitordirectory.co.uk"),
        };
        var firm = _deriver.Derive(listings, MakeRun(new[] { "london" }))[0];

        Assert.False(firm.IsContactable);
        Assert.False(firm.HasWebsite);
    }

    private static ParsedListing MakeListing(
        string slug, string name, string postcode, string location,
        double? rating = null, int? reviewCount = null,
        string tier = "basic", string? website = null,
        string source = "solicitors.com", string? phone = "020 1234 5678")
    {
        return new ParsedListing
        {
            Name = name,
            ProfileSlug = slug,
            Address = $"123 Test Street, {location}, {postcode}",
            Postcode = postcode,
            Phone = phone,
            Website = website,
            Rating = rating,
            ReviewCount = reviewCount,
            Location = location,
            Source = source
        };
    }
}
