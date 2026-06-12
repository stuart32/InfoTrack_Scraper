using InfoTrack.Infrastructure.Adapters;

namespace InfoTrack.Tests.Parsing;

public class SolicitorDirectoryAdapterTests
{
    private readonly SolicitorDirectoryAdapter _adapter = new(TestSites.Tsd);

    [Theory]
    [InlineData("london", 50)]
    [InlineData("birmingham", 50)]
    [InlineData("leeds", 50)]
    [InlineData("manchester", 50)]
    [InlineData("sheffield", 50)]
    [InlineData("bradford", 50)]
    [InlineData("liverpool", 50)]
    [InlineData("bristol", 50)]
    public void Parse_AllCities_Returns50FirmsPerPage(string city, int expected)
    {
        var html = FixtureHelper.LoadTsdFixture(city);
        var page = _adapter.Parse(html, city);
        Assert.Equal(expected, page.Listings.Count);
    }

    [Fact]
    public void Parse_AllCities_TotalIs400()
    {
        var cities = new[] { "london", "birmingham", "leeds", "manchester", "sheffield", "bradford", "liverpool", "bristol" };
        var total = cities.Sum(city =>
        {
            var html = FixtureHelper.LoadTsdFixture(city);
            return _adapter.Parse(html, city).Listings.Count;
        });
        Assert.Equal(400, total);
    }

    [Fact]
    public void Parse_London_FirstListing_HasCorrectSlug()
    {
        var html = FixtureHelper.LoadTsdFixture("london");
        var page = _adapter.Parse(html, "london");

        var first = page.Listings[0];
        Assert.Equal("child-child-law-limited", first.ProfileSlug);
    }

    [Fact]
    public void Parse_London_AllListingsHaveRequiredFields()
    {
        var html = FixtureHelper.LoadTsdFixture("london");
        var page = _adapter.Parse(html, "london");

        foreach (var listing in page.Listings)
        {
            Assert.False(string.IsNullOrEmpty(listing.Name), $"Missing name for slug {listing.ProfileSlug}");
            Assert.False(string.IsNullOrEmpty(listing.ProfileSlug), "Missing slug");
            Assert.Equal("london", listing.Location);
            Assert.Equal("thesolicitordirectory.co.uk", listing.Source);
        }
    }

    [Fact]
    public void Parse_London_JsonLdPostcodes_Extracted()
    {
        var html = FixtureHelper.LoadTsdFixture("london");
        var page = _adapter.Parse(html, "london");

        // JSON-LD provides postcodes for ~10 items per page
        var withPostcode = page.Listings.Where(l => l.Postcode is not null).ToList();
        Assert.True(withPostcode.Count >= 5, $"Expected at least 5 postcodes from JSON-LD, got {withPostcode.Count}");
    }

    [Fact]
    public void Parse_London_FirstJsonLdItem_HasPostcode()
    {
        var html = FixtureHelper.LoadTsdFixture("london");
        var page = _adapter.Parse(html, "london");

        // The first JSON-LD item should be CLH with postcode WC2N 5EJ
        var clh = page.Listings.First(l => l.ProfileSlug == "child-child-law-limited");
        Assert.Equal("WC2N 5EJ", clh.Postcode);
    }

    [Fact]
    public void BuildSearchUrl_Page1_NoPageParam()
    {
        var url = _adapter.BuildSearchUrl("London");
        Assert.Equal("https://thesolicitordirectory.co.uk/solicitors/london/conveyancing", url.ToString());
    }

    [Fact]
    public void BuildSearchUrl_Page2_IncludesPageParam()
    {
        var url = _adapter.BuildSearchUrl("London", 2);
        Assert.Equal("https://thesolicitordirectory.co.uk/solicitors/london/conveyancing?page=2", url.ToString());
    }

    [Fact]
    public void Parse_NamesAreDecoded()
    {
        var html = FixtureHelper.LoadTsdFixture("london");
        var page = _adapter.Parse(html, "london");

        // Any firm with & in name should be decoded (not &amp;)
        var ampFirm = page.Listings.FirstOrDefault(l => l.Name.Contains('&'));
        if (ampFirm is not null)
        {
            Assert.DoesNotContain("&amp;", ampFirm.Name);
        }
    }
}
