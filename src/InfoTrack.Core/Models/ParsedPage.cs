namespace InfoTrack.Core.Models;

public record ParsedPage(IReadOnlyList<ParsedListing> Listings, string? NextPageUrl = null);
