using InfoTrack.Infrastructure.Adapters;

namespace InfoTrack.Tests.Parsing;

public class SolicitorsComAdapterTests
{
    private readonly SolicitorsComAdapter _adapter = new(TestSites.SolicitorsCom);

    [Theory]
    [InlineData("london", 75)]
    [InlineData("birmingham", 75)]
    [InlineData("leeds", 50)]
    [InlineData("manchester", 75)]
    [InlineData("sheffield", 34)]
    [InlineData("bradford", 23)]
    [InlineData("liverpool", 46)]
    [InlineData("bristol", 62)]
    public void Parse_AllCities_ReturnsExpectedCounts(string city, int expected)
    {
        var html = FixtureHelper.LoadFixture(city);
        var page = _adapter.Parse(html, city);
        Assert.Equal(expected, page.Listings.Count);
    }

    [Fact]
    public void Parse_AllCities_TotalIs440()
    {
        var cities = new[] { "london", "birmingham", "leeds", "manchester", "sheffield", "bradford", "liverpool", "bristol" };
        var total = cities.Sum(city =>
        {
            var html = FixtureHelper.LoadFixture(city);
            return _adapter.Parse(html, city).Listings.Count;
        });
        Assert.Equal(440, total);
    }

    [Fact]
    public void Parse_London_AmphLettLissimore_ExtractsCorrectly()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var amphlett = page.Listings.First(l => l.ProfileSlug == "amphlett-lissimore");
        Assert.Equal("Amphlett Lissimore", amphlett.Name);
        Assert.Contains("SE19 3AF", amphlett.Address);
        Assert.Equal("SE19 3AF", amphlett.Postcode);
        Assert.NotNull(amphlett.Phone);
        Assert.Equal("london", amphlett.Location);
        Assert.Equal("solicitors.com", amphlett.Source);
    }

    [Fact]
    public void Parse_London_AmphLettLissimore_MultipleBranches()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var amphlettBranches = page.Listings.Where(l => l.ProfileSlug == "amphlett-lissimore").ToList();
        Assert.Equal(5, amphlettBranches.Count);
        Assert.True(amphlettBranches.Select(b => b.Postcode).Distinct().Count() >= 4);
    }

    [Fact]
    public void Parse_London_RatedFirm_HasRatingAndReviews()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var rated = page.Listings.First(l => l.Rating is not null && l.ReviewCount is not null);
        Assert.True(rated.Rating > 0 && rated.Rating <= 5.0);
        Assert.True(rated.ReviewCount > 0);
    }

    [Fact]
    public void Parse_London_QualitySolicitorsFranchise_NoPostcode()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var qs = page.Listings.First(l => l.ProfileSlug == "qualitysolicitors");
        Assert.Null(qs.Postcode);
        Assert.Contains("Expert Legal Advice", qs.Address);
    }

    [Fact]
    public void Parse_London_AllListingsHaveRequiredFields()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        foreach (var listing in page.Listings)
        {
            Assert.False(string.IsNullOrEmpty(listing.Name), $"Missing name for slug {listing.ProfileSlug}");
            Assert.False(string.IsNullOrEmpty(listing.ProfileSlug), "Missing slug");
            Assert.False(string.IsNullOrEmpty(listing.Address), $"Missing address for {listing.Name}");
            Assert.NotNull(listing.Phone);
            Assert.Equal("london", listing.Location);
            Assert.Equal("solicitors.com", listing.Source);
        }
    }

    [Fact]
    public void Parse_ExtractsBothWebsiteAndPhoneOnlyListings()
    {
        // Premium listings expose a website; basic listings only a phone. Both paths produce output.
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        Assert.Contains(page.Listings, l => l.Website is not null);  // premium tier parsed
        Assert.Contains(page.Listings, l => l.Website is null);      // basic tier parsed
        // Every listing with a website also has a phone (premium listings are fully contactable).
        Assert.All(page.Listings.Where(l => l.Website is not null), l => Assert.NotNull(l.Phone));
    }

    [Fact]
    public void BuildSearchUrl_ReturnsCorrectUrl()
    {
        var url = _adapter.BuildSearchUrl("London");
        Assert.Equal("https://www.solicitors.com/conveyancing+london.html", url.ToString());
    }

    [Fact]
    public void BuildSearchUrl_TrimsAndLowercases()
    {
        var url = _adapter.BuildSearchUrl("  Manchester  ");
        Assert.Equal("https://www.solicitors.com/conveyancing+manchester.html", url.ToString());
    }

    // --- Migrated from HtmlBlockSplitterTests ---

    [Theory]
    [InlineData("london", 37, 38)]
    [InlineData("birmingham", 12, 63)]
    [InlineData("leeds", 7, 43)]
    [InlineData("manchester", 8, 67)]
    [InlineData("sheffield", 6, 28)]
    [InlineData("bradford", 4, 19)]
    [InlineData("liverpool", 3, 43)]
    [InlineData("bristol", 3, 59)]
    public void Parse_AllCities_CorrectListingCounts(string city, int full, int basic)
    {
        // The inline counts are the premium/basic block split; we assert the block splitter
        // finds the right TOTAL (tier is no longer exposed on the output model).
        var html = FixtureHelper.LoadFixture(city);
        var page = _adapter.Parse(html, city);

        Assert.Equal(full + basic, page.Listings.Count);
    }

    [Fact]
    public void Parse_SkipsBannerBlocks()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        Assert.DoesNotContain(page.Listings, l => l.ProfileSlug == "irwinmitchell");
    }

    // --- Migrated from FieldExtractorsTests ---

    [Fact]
    public void Parse_AddressCleansNbsp()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        Assert.All(page.Listings, l => Assert.DoesNotContain("&nbsp;", l.Address));
    }

    [Fact]
    public void Parse_UnratedFirm_HasNullRating()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var unrated = page.Listings.First(l => l.Rating is null);
        Assert.Null(unrated.Rating);
        Assert.Null(unrated.ReviewCount);
    }

    [Fact]
    public void Parse_FullTier_HasDescription()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var amphlett = page.Listings.First(l => l.ProfileSlug == "amphlett-lissimore");
        Assert.NotNull(amphlett.Description);
        Assert.Contains("conveyancing", amphlett.Description, StringComparison.OrdinalIgnoreCase);
    }


    [Fact]
    public void Parse_BradfordIncompletePostcode_ReturnsNull()
    {
        var html = FixtureHelper.LoadFixture("bradford");
        var page = _adapter.Parse(html, "bradford");

        // Check that incomplete postcodes (like "BD1 4P") are correctly returned as null
        var incompleteAddr = page.Listings.FirstOrDefault(l =>
            l.Address.Contains("BD1 4P") && !l.Address.Contains("BD1 4PB"));

        if (incompleteAddr is not null)
            Assert.Null(incompleteAddr.Postcode);
    }

    // --- Migrated from TierExtractorTests ---

    [Fact]
    public void Parse_FullTier_PhoneStartsWithZero()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var fullListing = page.Listings.First(l => l.Website is not null);
        Assert.NotNull(fullListing.Phone);
        Assert.Matches(@"^0\d", fullListing.Phone);
    }

    [Fact]
    public void Parse_BasicTier_PhoneStartsWithZero()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var basicListing = page.Listings.First(l => l.Website is null);
        Assert.NotNull(basicListing.Phone);
        Assert.Matches(@"^0\d", basicListing.Phone);
    }

    [Fact]
    public void Parse_AllFullTierHavePhones()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var fullListings = page.Listings.Where(l => l.Website is not null);
        Assert.All(fullListings, l => Assert.NotNull(l.Phone));
    }

    [Fact]
    public void Parse_AllBasicTierHavePhones()
    {
        var html = FixtureHelper.LoadFixture("london");
        var page = _adapter.Parse(html, "london");

        var basicListings = page.Listings.Where(l => l.Website is null);
        Assert.All(basicListings, l => Assert.NotNull(l.Phone));
    }
}
