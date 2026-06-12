using InfoTrack.Core.Models;

namespace InfoTrack.Core.Services;

/// <summary>
/// The stable identity of a listing across runs: source + profile slug + location.
/// Used to dedupe the same listing seen in multiple runs (keeping the most recent) and to
/// match listings between runs for change detection. Distinct from <see cref="ContentHasher"/>,
/// which captures whether a listing's *content* changed.
/// </summary>
public static class ListingKey
{
    public static string For(ParsedListing listing) =>
        $"{listing.Source}|{listing.ProfileSlug}|{listing.Location}";
}
