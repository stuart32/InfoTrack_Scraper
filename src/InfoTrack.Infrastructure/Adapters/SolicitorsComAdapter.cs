using System.Text.RegularExpressions;
using InfoTrack.Core.Configuration;
using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Core.Services;
using InfoTrack.Infrastructure.Parsing;

namespace InfoTrack.Infrastructure.Adapters;

public partial class SolicitorsComAdapter : ISiteAdapter
{
    public const string SiteName = "solicitors.com";

    private readonly SiteConfig _config;
    public SolicitorsComAdapter(SiteConfig config) => _config = config;

    [GeneratedRegex(@"\((\d[\d,]*)\)")]
    private static partial Regex ReviewCountPattern();

    public string Name => _config.Name;
    public int MaxPages => _config.MaxPages;
    public int ThrottleMs => _config.ThrottleMs;

    public Uri BuildSearchUrl(string location, int page = 1)
    {
        var city = location.ToLowerInvariant().Trim();
        var path = _config.UrlTemplate.Replace("{location}", city);
        return new Uri($"{_config.BaseUrl}/{path}");
    }

    public ParsedPage Parse(string html, string location)
    {
        var blocks = FindListingBlocks(html);
        var listings = new List<ParsedListing>();

        foreach (var (block, tier) in blocks)
        {
            var listing = ParseBlock(block, tier, location);
            if (listing is not null)
                listings.Add(listing);
        }

        return new ParsedPage(listings);
    }

    /// <summary>
    /// Find all result-item blocks, skipping ad banners.
    /// </summary>
    private static List<(HtmlSlice Block, string Tier)> FindListingBlocks(string html)
    {
        var allResults = HtmlQuery.FindAll(html, "div", "result-item");

        return allResults
            .Where(block => !IsInsideBanner(html, block.Start))
            .Select(block => (block, block.HasClass("item-small") ? "basic" : "full"))
            .ToList();
    }

    /// <summary>
    /// Check if a position in the HTML is inside a banner container.
    /// Looks back from the position to see if a banner-block/banner-holder div is still open.
    /// </summary>
    private static bool IsInsideBanner(string html, int position)
    {
        var lookBack = Math.Max(0, position - 200);
        var preceding = html[lookBack..position];

        var lastBannerBlock = preceding.LastIndexOf("banner-block", StringComparison.Ordinal);
        var lastBannerHolder = preceding.LastIndexOf("banner-holder", StringComparison.Ordinal);
        var lastCloseDiv = preceding.LastIndexOf("</div>", StringComparison.Ordinal);

        var lastBanner = Math.Max(lastBannerBlock, lastBannerHolder);
        return lastBanner != -1 && lastBanner > lastCloseDiv;
    }

    private ParsedListing? ParseBlock(HtmlSlice block, string tier, string location)
    {
        // --- Shared fields (both tiers) ---
        var nameEl = block.QueryFirst("span", "h2");
        var name = nameEl?.DirectText ?? "";

        var linkMap = block.QueryFirst("a", "link-map");
        var slug = ExtractSlug(linkMap?.Attr("href"));

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(slug))
            return null;

        var address = linkMap?.QueryFirst("address")?.Text ?? "";
        var postcode = PostcodeNormaliser.Extract(address);

        // Rating: count star icons inside the rev-results span
        var revResults = nameEl?.QueryFirst("span", "rev-results");
        double? rating = null;
        int? reviewCount = null;

        if (revResults is not null)
        {
            var fullStars = revResults.Count("star-full");
            var halfStars = revResults.Count("star-half");
            rating = fullStars + (halfStars * 0.5);

            var reviewMatch = ReviewCountPattern().Match(revResults.Text);
            if (reviewMatch.Success)
            {
                var countText = reviewMatch.Groups[1].Value.Replace(",", "");
                if (int.TryParse(countText, out var count))
                    reviewCount = count;
            }
        }

        var description = block.QueryFirst("p")?.Text;

        // --- Tier-specific fields ---
        string? phone;
        string? website;

        if (tier == "full")
        {
            // Full tier: phone inside phone-block div, website via fa-globe icon
            var phoneBlock = block.QueryFirst("div", "phone-block");
            var phoneLink = phoneBlock?.QueryFirst("a");
            phone = phoneLink?.Text;

            website = FindWebsiteUrl(block);
        }
        else
        {
            // Basic tier: phone on a.tel element, no website
            var telLink = block.QueryFirst("a", "tel");
            phone = telLink?.Text;
            website = null;
        }

        return new ParsedListing
        {
            Name = name,
            ProfileSlug = slug,
            Address = address,
            Postcode = postcode,
            Phone = PhoneNormaliser.Normalise(phone),
            Website = website,
            Rating = rating,
            ReviewCount = reviewCount,
            Description = description,
            Location = location.ToLowerInvariant(),
            Source = Name
        };
    }

    /// <summary>Extract the slug from a profile URL like "/firm-name.html".</summary>
    private static string? ExtractSlug(string? href)
    {
        if (href is null) return null;

        // Strip leading slash and .html extension
        var path = href.TrimStart('/');
        if (path.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            path = path[..^5];

        return string.IsNullOrEmpty(path) ? null : path;
    }

    /// <summary>
    /// Find the website URL from a full-tier listing.
    /// Looks for an anchor with rel="nofollow" containing a fa-globe icon.
    /// </summary>
    private static string? FindWebsiteUrl(HtmlSlice block)
    {
        var links = block.QueryAll("a");
        foreach (var link in links)
        {
            if (link.Contains("fa-globe") || link.Contains("fa fa-globe"))
            {
                var href = link.Attr("href");
                if (href is not null && href.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    return href;
            }
        }
        return null;
    }
}
