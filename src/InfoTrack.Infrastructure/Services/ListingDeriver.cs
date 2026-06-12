using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Core.Services;

namespace InfoTrack.Infrastructure.Services;

/// <summary>
/// Unions all runs' listings into one row per <see cref="ListingKey"/>, keeping the latest version.
/// </summary>
public class ListingDeriver
{
    public IReadOnlyList<ParsedListing> Derive(IReadOnlyList<StoredRun> runs)
    {
        var byKey = new Dictionary<string, ParsedListing>(StringComparer.OrdinalIgnoreCase);
        foreach (var stored in runs)
            foreach (var listing in stored.Listings)
                byKey[ListingKey.For(listing)] = listing;
        return byKey.Values.ToList();
    }
}
