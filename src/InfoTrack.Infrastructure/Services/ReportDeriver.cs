using InfoTrack.Core.Models;

namespace InfoTrack.Infrastructure.Services;

/// <summary>
/// Derives the <see cref="ProspectReport"/> (the "standard report layout") from the
/// already-derived firm list. Pure function over firms — no store or network access.
/// </summary>
public class ReportDeriver
{
    public ProspectReport Derive(IReadOnlyList<Firm> firms)
    {
        return new ProspectReport
        {
            TotalFirms = firms.Count,
            NewThisRun = firms.Count(f => f.IsNew),
            ContactableCount = firms.Count(f => f.IsContactable),
            MultiSourceCount = firms.Count(f => f.Sources.Count > 1),
            CityDensity = DeriveCityDensity(firms),
            RatingDistribution = DeriveRatingDistribution(firms),
            SourceBreakdown = DeriveSourceBreakdown(firms)
        };
    }

    /// <summary>A firm counts toward every city it has a branch in (multi-city firms appear in each).</summary>
    private static List<CityDensity> DeriveCityDensity(IReadOnlyList<Firm> firms)
    {
        return firms
            .SelectMany(f => f.Branches.Select(b => b.Location), (f, city) => (City: city, Firm: f))
            .GroupBy(x => x.City, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var distinctFirms = g.Select(x => x.Firm).Distinct().ToList();
                var mostReviewed = distinctFirms
                    .Where(f => f.TotalReviews > 0)
                    .OrderByDescending(f => f.TotalReviews)
                    .FirstOrDefault();
                return new CityDensity(
                    g.Key,
                    distinctFirms.Count,
                    mostReviewed?.Name,
                    mostReviewed?.TotalReviews ?? 0);
            })
            .OrderByDescending(c => c.FirmCount)
            .ToList();
    }

    private static List<RatingBucket> DeriveRatingDistribution(IReadOnlyList<Firm> firms)
    {
        int top = 0, high = 0, mid = 0, low = 0, unrated = 0;
        foreach (var f in firms)
        {
            switch (f.AverageRating)
            {
                case null: unrated++; break;
                case >= 4.5: top++; break;
                case >= 4.0: high++; break;
                case >= 3.0: mid++; break;
                default: low++; break;
            }
        }
        return new List<RatingBucket>
        {
            new("4.5+", top),
            new("4.0–4.4", high),
            new("3.0–3.9", mid),
            new("Below 3.0", low),
            new("Unrated", unrated),
        };
    }

    private static List<SourceCount> DeriveSourceBreakdown(IReadOnlyList<Firm> firms)
    {
        return firms
            .SelectMany(f => f.Sources)
            .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
            .Select(g => new SourceCount(g.Key, g.Count()))
            .OrderByDescending(s => s.FirmCount)
            .ToList();
    }
}
