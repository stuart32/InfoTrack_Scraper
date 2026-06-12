using InfoTrack.Core.Models;

namespace InfoTrack.Core.Interfaces;

public interface ISiteAdapter
{
    string Name { get; }

    /// <summary>
    /// Maximum pages to scrape per location. Default 1 (single page).
    /// Adapters override this only for genuine pagination (distinct pages of results).
    /// </summary>
    int MaxPages => 1;

    /// <summary>Polite delay (ms) between genuine page requests within a location. Default 500.</summary>
    int ThrottleMs => 500;

    Uri BuildSearchUrl(string location, int page = 1);
    ParsedPage Parse(string html, string location);
}
