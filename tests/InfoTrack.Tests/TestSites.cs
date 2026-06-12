using InfoTrack.Core.Configuration;

namespace InfoTrack.Tests;

/// <summary>Canonical SiteConfigs for tests (ThrottleMs 0 so tests don't sleep).</summary>
public static class TestSites
{
    public static SiteConfig SolicitorsCom => new()
    {
        Name = "solicitors.com",
        BaseUrl = "https://www.solicitors.com",
        UrlTemplate = "conveyancing+{location}.html",
        ThrottleMs = 0,
        MaxPages = 1,
        Enabled = true,
    };

    public static SiteConfig Tsd => new()
    {
        Name = "thesolicitordirectory.co.uk",
        BaseUrl = "https://thesolicitordirectory.co.uk",
        UrlTemplate = "solicitors/{location}/conveyancing",
        ThrottleMs = 0,
        MaxPages = 2,
        Enabled = true,
    };
}
