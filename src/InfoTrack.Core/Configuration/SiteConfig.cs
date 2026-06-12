namespace InfoTrack.Core.Configuration;

// Per-source scrape settings, bound from the "SiteConfigs" array in appsettings.json.
public class SiteConfig
{
    public required string Name { get; set; }
    public required string BaseUrl { get; set; }

    // Path appended to BaseUrl; "{location}" is replaced with the lowercase city.
    public required string UrlTemplate { get; set; }

    // Delay between page requests within a location.
    public int ThrottleMs { get; set; } = 500;

    // Pages to fetch per location.
    public int MaxPages { get; set; } = 1;

    // When false, the source is skipped.
    public bool Enabled { get; set; } = true;
}
