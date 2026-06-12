using System.Security.Cryptography;
using System.Text;
using InfoTrack.Core.Models;

namespace InfoTrack.Core.Services;

// Hashes a listing's content for change detection across runs.
public static class ContentHasher
{
    public static string Compute(ParsedListing listing)
    {
        var canonical = string.Join("|",
            listing.Name,
            listing.ProfileSlug,
            listing.Address,
            listing.Postcode ?? "",
            listing.Phone ?? "",
            listing.Website ?? "",
            listing.Rating?.ToString("F1") ?? "",
            listing.ReviewCount?.ToString() ?? "",
            listing.Description ?? "",
            listing.Location,
            listing.Source);

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(bytes)[..16];
    }

    public static ParsedListing WithHash(ParsedListing listing)
    {
        return listing with { ContentHash = Compute(listing) };
    }
}
