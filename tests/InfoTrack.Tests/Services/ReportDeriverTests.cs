using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Tests.Services;

public class ReportDeriverTests
{
    private readonly ReportDeriver _deriver = new();

    [Fact]
    public void Derive_CountsHeadlineTotals()
    {
        var firms = new List<Firm>
        {
            MakeFirm("a", "Firm A", "london", reviews: 5, isNew: true, contactable: true, sources: new[] { "solicitors.com" }),
            MakeFirm("b", "Firm B", "london", reviews: 200, contactable: true, sources: new[] { "solicitors.com", "thesolicitordirectory.co.uk" }),
            MakeFirm("c", "Firm C", "leeds", reviews: 0, contactable: false, sources: new[] { "thesolicitordirectory.co.uk" }),
        };

        var report = _deriver.Derive(firms);

        Assert.Equal(3, report.TotalFirms);
        Assert.Equal(1, report.NewThisRun);
        Assert.Equal(2, report.ContactableCount);
        Assert.Equal(1, report.MultiSourceCount);
    }

    [Fact]
    public void Derive_CityDensity_CountsFirmsPerCityAndMostReviewed()
    {
        var firms = new List<Firm>
        {
            MakeFirm("a", "Firm A", "london", reviews: 50),
            MakeFirm("b", "Firm B", "london", reviews: 300),
            MakeFirm("c", "Firm C", "leeds", reviews: 10),
        };

        var report = _deriver.Derive(firms);

        var london = report.CityDensity.Single(c => c.City == "london");
        Assert.Equal(2, london.FirmCount);
        Assert.Equal("Firm B", london.MostReviewedFirm); // 300 > 50
        Assert.Equal(300, london.MostReviewedCount);

        // Density is sorted by firm count desc → london first
        Assert.Equal("london", report.CityDensity[0].City);
    }

    [Fact]
    public void Derive_MultiCityFirm_CountsInEachCity()
    {
        var firm = MakeFirm("multi", "Multi City Firm", "london", reviews: 20);
        // add a second branch in a different city
        firm = firm with
        {
            Branches = new List<Branch>
            {
                MakeBranch("london"),
                MakeBranch("birmingham"),
            }
        };

        var report = _deriver.Derive(new List<Firm> { firm });

        Assert.Equal(1, report.CityDensity.Single(c => c.City == "london").FirmCount);
        Assert.Equal(1, report.CityDensity.Single(c => c.City == "birmingham").FirmCount);
    }

    [Fact]
    public void Derive_RatingDistribution_BucketsCorrectly()
    {
        var firms = new List<Firm>
        {
            MakeFirm("a", "A", "london", rating: 4.8),
            MakeFirm("b", "B", "london", rating: 4.2),
            MakeFirm("c", "C", "london", rating: 3.5),
            MakeFirm("d", "D", "london", rating: 2.0),
            MakeFirm("e", "E", "london", rating: null),
        };

        var report = _deriver.Derive(firms);
        int Bucket(string label) => report.RatingDistribution.Single(b => b.Label == label).Count;

        Assert.Equal(1, Bucket("4.5+"));
        Assert.Equal(1, Bucket("4.0–4.4"));
        Assert.Equal(1, Bucket("3.0–3.9"));
        Assert.Equal(1, Bucket("Below 3.0"));
        Assert.Equal(1, Bucket("Unrated"));
    }

    [Fact]
    public void Derive_SourceBreakdown_CountsFirmsPerSource()
    {
        var firms = new List<Firm>
        {
            MakeFirm("a", "A", "london", sources: new[] { "solicitors.com" }),
            MakeFirm("b", "B", "london", sources: new[] { "solicitors.com", "thesolicitordirectory.co.uk" }),
        };

        var report = _deriver.Derive(firms);

        Assert.Equal(2, report.SourceBreakdown.Single(s => s.Source == "solicitors.com").FirmCount);
        Assert.Equal(1, report.SourceBreakdown.Single(s => s.Source == "thesolicitordirectory.co.uk").FirmCount);
    }

    private static Firm MakeFirm(
        string key, string name, string city,
        int reviews = 0, double? rating = null, bool isNew = false,
        bool contactable = true, string[]? sources = null)
    {
        return new Firm
        {
            FirmKey = key,
            Name = name,
            FirstSeenRunId = "run-1",
            LastSeenRunId = "run-1",
            Branches = new List<Branch> { MakeBranch(city) },
            Sources = sources ?? new[] { "solicitors.com" },
            IsNew = isNew,
            TotalReviews = reviews,
            AverageRating = rating,
            LeadScore = 0,
            HasWebsite = false,
            IsContactable = contactable
        };
    }

    private static Branch MakeBranch(string city) => new()
    {
        BranchKey = $"{city}-branch",
        FirmKey = "firm",
        Source = "solicitors.com",
        Location = city,
        Address = $"1 Test St, {city}"
    };
}
