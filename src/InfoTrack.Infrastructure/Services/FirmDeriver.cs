using InfoTrack.Core.Models;
using InfoTrack.Core.Services;

namespace InfoTrack.Infrastructure.Services;

public class FirmDeriver
{

    /// <summary>
    /// Derive firms from listings in the current run, with optional history for NEW detection.
    /// Cross-source matching: listings from different sources are matched by normalised firm name.
    /// </summary>
    public IReadOnlyList<Firm> Derive(
        IReadOnlyList<ParsedListing> currentListings,
        ScrapeRun run,
        string[]? filterLocations = null,
        IReadOnlyList<ParsedListing>? priorListings = null)
    {
        var filtered = filterLocations is { Length: > 0 }
            ? currentListings.Where(l => filterLocations.Contains(l.Location, StringComparer.OrdinalIgnoreCase)).ToList()
            : currentListings.ToList();

        // Build a set of normalised names seen in all prior runs (for NEW detection)
        var priorFirmNames = priorListings is { Count: > 0 }
            ? priorListings.Select(l => FirmNameNormaliser.Normalise(l.Name)).ToHashSet()
            : new HashSet<string>();

        // Group listings by normalised name (cross-source matching)
        var firmGroups = filtered.GroupBy(l => FirmNameNormaliser.Normalise(l.Name));
        var firms = new List<Firm>();

        foreach (var group in firmGroups)
        {
            var normalisedName = group.Key;
            if (string.IsNullOrEmpty(normalisedName))
                continue;

            var firmListings = group.ToList();
            var branches = DeriveBranches(firmListings);
            var firstListing = firmListings[0];

            // Use the first available slug as the firm key (prefer the primary source)
            var firmKey = firstListing.ProfileSlug;

            // Sources that reported this firm
            var sources = firmListings.Select(l => l.Source).Distinct().OrderBy(s => s).ToList();

            // Reviews and rating: take max across all branches/sources
            var totalReviews = branches.Max(b => b.ReviewCount ?? 0);
            var averageRating = branches
                .Where(b => b.Rating is not null)
                .Select(b => b.Rating)
                .FirstOrDefault();
            var leadScore = LeadScorer.Compute(averageRating, totalReviews, branches.Count);

            // NEW detection: firm name not seen in any prior run
            var isNew = priorFirmNames.Count > 0 && !priorFirmNames.Contains(normalisedName);

            // Best name: prefer the longest version (usually most complete)
            var name = firmListings
                .Select(l => l.Name)
                .OrderByDescending(n => n.Length)
                .First();

            // --- Sales signals ---
            var website = firmListings.FirstOrDefault(l => l.Website is not null)?.Website;
            var hasWebsite = website is not null;
            var isContactable = hasWebsite || branches.Any(b => !string.IsNullOrWhiteSpace(b.Phone));

            firms.Add(new Firm
            {
                FirmKey = firmKey,
                Name = name,
                Website = website,
                FirstSeenRunId = run.Id,
                LastSeenRunId = run.Id,
                Branches = branches,
                Sources = sources,
                IsNew = isNew,
                TotalReviews = totalReviews,
                AverageRating = averageRating,
                LeadScore = leadScore,
                HasWebsite = hasWebsite,
                IsContactable = isContactable
            });
        }

        return firms.OrderByDescending(f => f.LeadScore).ThenBy(f => f.Name).ToList();
    }

    private static List<Branch> DeriveBranches(List<ParsedListing> listings)
    {
        // Process listings with postcodes first (richer data), then those with phones.
        var sorted = listings
            .OrderByDescending(l => l.Postcode is not null ? 1 : 0)
            .ThenByDescending(l => l.Phone is not null ? 1 : 0)
            .ToList();

        // branchKey -> primary listing + the set of sources that reported it.
        var byKey = new Dictionary<string, (ParsedListing Listing, HashSet<string> Sources)>();
        var order = new List<string>(); // preserve first-seen order
        // firm+city -> branchKeys of postcoded branches there (to attach suppressed sources to).
        var cityPostcoded = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var listing in sorted)
        {
            var normName = FirmNameNormaliser.Normalise(listing.Name);
            var normPostcode = listing.Postcode?.ToUpperInvariant().Trim() ?? "";
            var branchKey = $"{normName}|{normPostcode}";
            var cityKey = $"{normName}|{listing.Location.ToLowerInvariant()}";

            // Exact duplicate (same firm + same postcode) — record the corroborating source.
            if (byKey.TryGetValue(branchKey, out var existing))
            {
                existing.Sources.Add(listing.Source);
                continue;
            }

            // Postcode-less listing: if a postcoded branch already exists for this firm in this
            // city it's a weaker duplicate — suppress it, but credit its source as corroboration.
            if (string.IsNullOrEmpty(normPostcode) && cityPostcoded.TryGetValue(cityKey, out var keys))
            {
                foreach (var k in keys) byKey[k].Sources.Add(listing.Source);
                continue;
            }

            byKey[branchKey] = (listing, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { listing.Source });
            order.Add(branchKey);

            if (!string.IsNullOrEmpty(normPostcode))
            {
                if (!cityPostcoded.TryGetValue(cityKey, out var list))
                    cityPostcoded[cityKey] = list = new List<string>();
                list.Add(branchKey);
            }
        }

        return order.Select(k =>
        {
            var (l, sources) = byKey[k];
            return new Branch
            {
                BranchKey = k,
                FirmKey = l.ProfileSlug,
                Source = l.Source,
                Sources = sources.OrderBy(s => s).ToList(),
                Location = l.Location,
                Address = l.Address,
                Postcode = l.Postcode,
                Phone = l.Phone,
                Rating = l.Rating,
                ReviewCount = l.ReviewCount,
                Description = l.Description
            };
        }).ToList();
    }
}
