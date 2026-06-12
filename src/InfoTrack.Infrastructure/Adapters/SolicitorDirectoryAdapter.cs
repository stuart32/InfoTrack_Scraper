using System.Text.Json;
using System.Text.RegularExpressions;
using InfoTrack.Core.Configuration;
using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Core.Services;
using InfoTrack.Infrastructure.Parsing;

namespace InfoTrack.Infrastructure.Adapters;

// Adapter for The Solicitor Directory: parses firm cards and reads postcodes from JSON-LD.
public partial class SolicitorDirectoryAdapter : ISiteAdapter
{
    public const string SiteName = "thesolicitordirectory.co.uk";

    private readonly SiteConfig _config;
    public SolicitorDirectoryAdapter(SiteConfig config) => _config = config;

    [GeneratedRegex(@"Est\.\s*<!--\s*-->\s*(\d+)\s*<!--\s*-->y")]
    private static partial Regex EstablishedYearsPattern();

    [GeneratedRegex(@"(\d+\.?\d*)\s*</span>.*?(\d+)\s*Google\s*reviews?", RegexOptions.Singleline)]
    private static partial Regex GoogleRatingPattern();

    public string Name => _config.Name;
    public int MaxPages => _config.MaxPages;
    public int ThrottleMs => _config.ThrottleMs;

    public Uri BuildSearchUrl(string location, int page = 1)
    {
        var city = location.ToLowerInvariant().Trim();
        var path = _config.UrlTemplate.Replace("{location}", city);
        var url = $"{_config.BaseUrl}/{path}";
        if (page > 1)
            url += $"?page={page}";
        return new Uri(url);
    }

    public ParsedPage Parse(string html, string location)
    {
        // Extract postcodes from JSON-LD (available for ~10 items per page)
        var postcodesBySlug = ExtractJsonLdPostcodes(html);

        // Parse all 50 firm cards from HTML
        var listings = ParseHtmlCards(html, location, postcodesBySlug);

        return new ParsedPage(listings);
    }

    /// <summary>
    /// Extract postcodes from the JSON-LD ItemList block.
    /// Returns a dictionary of slug -> postcode.
    /// </summary>
    private static Dictionary<string, string> ExtractJsonLdPostcodes(string html)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Find all JSON-LD script blocks
        var scripts = HtmlQuery.FindAll(html, "script");
        foreach (var script in scripts)
        {
            if (!script.OuterHtml.Contains("application/ld+json"))
                continue;

            try
            {
                var json = JsonDocument.Parse(script.InnerHtml);
                var root = json.RootElement;

                if (root.TryGetProperty("@type", out var typeEl) && typeEl.GetString() == "ItemList"
                    && root.TryGetProperty("itemListElement", out var items))
                {
                    foreach (var item in items.EnumerateArray())
                    {
                        if (!item.TryGetProperty("item", out var firm))
                            continue;

                        var url = firm.TryGetProperty("url", out var urlEl) ? urlEl.GetString() : null;
                        var slug = ExtractSlugFromUrl(url);
                        if (slug is null) continue;

                        if (firm.TryGetProperty("address", out var addr)
                            && addr.TryGetProperty("postalCode", out var pcEl))
                        {
                            var postcode = pcEl.GetString();
                            if (!string.IsNullOrEmpty(postcode))
                                result[slug] = postcode;
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Skip malformed JSON-LD blocks
            }
        }

        return result;
    }

    /// <summary>
    /// Parse firm listings from HTML card elements.
    /// Cards are <a> tags with href="/firm/{slug}" containing firm details.
    /// </summary>
    private List<ParsedListing> ParseHtmlCards(string html, string location,
        Dictionary<string, string> postcodesBySlug)
    {
        var listings = new List<ParsedListing>();

        // Find all anchor tags linking to firm profiles
        var allLinks = HtmlQuery.FindAll(html, "a");

        foreach (var link in allLinks)
        {
            var href = link.Attr("href");
            if (href is null || !href.StartsWith("/firm/"))
                continue;

            // This is a firm card
            var slug = href[6..]; // strip "/firm/"
            if (string.IsNullOrEmpty(slug))
                continue;

            // Extract firm name from <h3> inside the card
            var h3 = link.QueryFirst("h3");
            var name = h3?.Text ?? "";
            if (string.IsNullOrEmpty(name))
                continue;

            // Location from the card (span after map-pin icon)
            var cardLocation = location.ToLowerInvariant();

            // Postcode from JSON-LD if available
            string? postcode = null;
            if (postcodesBySlug.TryGetValue(slug, out var pc))
                postcode = PostcodeNormaliser.Extract(pc) ?? pc;

            // Rating and reviews (most cards show "No reviews yet")
            double? rating = null;
            int? reviewCount = null;
            var ratingMatch = GoogleRatingPattern().Match(link.InnerHtml);
            if (ratingMatch.Success)
            {
                if (double.TryParse(ratingMatch.Groups[1].Value, out var r))
                    rating = r;
                if (int.TryParse(ratingMatch.Groups[2].Value, out var rc))
                    reviewCount = rc;
            }

            // Established years (informational)
            var estMatch = EstablishedYearsPattern().Match(link.InnerHtml);
            var description = estMatch.Success ? $"Established {estMatch.Groups[1].Value} years" : null;

            // Build address from available data
            var address = postcode is not null ? $"{name}, {postcode}" : name;

            listings.Add(new ParsedListing
            {
                Name = name,
                ProfileSlug = slug,
                Address = address,
                Postcode = postcode,
                Phone = null, // Not available on listing pages
                Website = null, // Not available on listing pages
                Rating = rating,
                ReviewCount = reviewCount,
                Description = description,
                Location = cardLocation,
                Source = Name
            });
        }

        return listings;
    }

    /// <summary>Extract slug from a full profile URL.</summary>
    private static string? ExtractSlugFromUrl(string? url)
    {
        if (url is null) return null;
        var idx = url.LastIndexOf("/firm/", StringComparison.Ordinal);
        if (idx == -1) return null;
        return url[(idx + 6)..].TrimEnd('/');
    }
}
