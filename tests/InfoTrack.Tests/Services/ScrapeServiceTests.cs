using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Core.Services;
using InfoTrack.Infrastructure.Repositories;
using InfoTrack.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace InfoTrack.Tests.Services;

public class ScrapeServiceTests
{
    /// <summary>
    /// A test adapter that returns fixed listings for each location.
    /// </summary>
    private class FakeAdapter : ISiteAdapter
    {
        private readonly Dictionary<string, List<ParsedListing>> _data = new();
        public int MaxPagesValue { get; set; } = 1;

        public string Name => "test-source";
        public int MaxPages => MaxPagesValue;

        public void SetListings(string location, List<ParsedListing> listings) =>
            _data[location] = listings;

        /// <summary>
        /// For multi-page tests: split listings by page. Page 1 gets first 50, page 2 gets rest.
        /// </summary>
        public void SetListingsMultiPage(string location, List<ParsedListing> page1, List<ParsedListing> page2)
        {
            _data[$"{location}|1"] = page1;
            _data[$"{location}|2"] = page2;
        }

        public Uri BuildSearchUrl(string location, int page = 1) =>
            new($"http://test/{location}?page={page}");

        public ParsedPage Parse(string html, string location)
        {
            // html contains the location and page encoded by FakeHttpHandler
            var parts = html.Split('|');
            var loc = parts[0];
            var page = parts.Length > 1 ? int.Parse(parts[1]) : 1;

            var key = MaxPagesValue > 1 ? $"{loc}|{page}" : loc;
            return new ParsedPage(_data.TryGetValue(key, out var listings) ? listings : new());
        }
    }

    /// <summary>
    /// A fake HttpMessageHandler that returns the location and page as "HTML"
    /// so the FakeAdapter can decode it.
    /// </summary>
    private class FakeHttpHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Parse location and page from URL: http://test/{location}?page={page}
            var path = request.RequestUri!.AbsolutePath.TrimStart('/');
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query);
            var page = query["page"] ?? "1";

            return Task.FromResult(new HttpResponseMessage
            {
                Content = new StringContent($"{path}|{page}")
            });
        }
    }

    private static (ScrapeService service, InMemoryRunRepository store, FakeAdapter adapter) CreateService()
    {
        var adapter = new FakeAdapter();
        var store = new InMemoryRunRepository();
        var handler = new FakeHttpHandler();
        var factory = new TestHttpClientFactory(handler);
        var service = new ScrapeService(new[] { adapter }, factory, store, new ListingDeriver(), NullLogger<ScrapeService>.Instance);
        return (service, store, adapter);
    }

    private static ParsedListing MakeListing(
        string slug, string name, string postcode, string location,
        string? phone = "020 1234 5678", double? rating = null)
    {
        return new ParsedListing
        {
            Name = name,
            ProfileSlug = slug,
            Address = $"123 Test Street, {postcode}",
            Postcode = postcode,
            Phone = phone,
            Website = null,
            Rating = rating,
            ReviewCount = rating is not null ? 10 : null,
            Location = location,
            Source = "test-source"
        };
    }

    // --- Content-hash dedup tests ---

    [Fact]
    public async Task RunAsync_FirstRun_SavesAllListings()
    {
        var (service, store, adapter) = CreateService();
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        });

        var result = await service.RunAsync(new[] { "london" });

        Assert.False(result.WasUnchanged);
        var runs = await store.GetAllRunsAsync();
        Assert.Single(runs);
        Assert.Equal(2, runs[0].Listings.Count);
        // Content hashes should be populated
        Assert.All(runs[0].Listings, l => Assert.NotNull(l.ContentHash));
    }

    [Fact]
    public async Task RunAsync_IdenticalSecondRun_SkipsSaving()
    {
        var (service, store, adapter) = CreateService();
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        });

        var result1 = await service.RunAsync(new[] { "london" });
        Assert.False(result1.WasUnchanged);

        var result2 = await service.RunAsync(new[] { "london" });
        Assert.True(result2.WasUnchanged);
        Assert.Equal(result1.RunId, result2.RunId); // same run ID returned

        var runs = await store.GetAllRunsAsync();
        Assert.Single(runs); // no new run saved
    }

    [Fact]
    public async Task RunAsync_ChangedListing_SavesNewRun()
    {
        var (service, store, adapter) = CreateService();

        // First run
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london", phone: "020 1111 1111"),
        });
        await service.RunAsync(new[] { "london" });

        // Second run with changed phone number
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london", phone: "020 2222 2222"),
        });
        var result2 = await service.RunAsync(new[] { "london" });

        Assert.False(result2.WasUnchanged);
        var runs = await store.GetAllRunsAsync();
        Assert.Equal(2, runs.Count);

        // Check change stats
        var latestRun = runs[^1].Run;
        Assert.Equal(0, latestRun.AddedCount);
        Assert.Equal(1, latestRun.ChangedCount);
        Assert.Equal(0, latestRun.RemovedCount);
        Assert.Equal(0, latestRun.UnchangedCount);
    }

    [Fact]
    public async Task RunAsync_NewListing_SavesWithAddedCount()
    {
        var (service, store, adapter) = CreateService();

        // First run
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
        });
        await service.RunAsync(new[] { "london" });

        // Second run with an additional listing
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        });
        var result2 = await service.RunAsync(new[] { "london" });

        Assert.False(result2.WasUnchanged);
        var latestRun = (await store.GetAllRunsAsync())[^1].Run;
        Assert.Equal(1, latestRun.AddedCount);
        Assert.Equal(0, latestRun.ChangedCount);
        Assert.Equal(0, latestRun.RemovedCount);
        Assert.Equal(1, latestRun.UnchangedCount);
    }

    [Fact]
    public async Task RunAsync_SubsetSampleWithNoChanges_IsSkippedAndNotRemoved()
    {
        // Cumulative model: a firm absent from a later sample is NOT removed — it stays in
        // history. A run that is a pure subset of known listings with identical content carries
        // no new information, so it is not re-saved (keeps the append-only store lean).
        var (service, store, adapter) = CreateService();

        // First run with 2 listings
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
            MakeListing("firm-b", "Firm B", "EF3 4GH", "london"),
        });
        var result1 = await service.RunAsync(new[] { "london" });

        // Second run sampled only firm-a (firm-b rotated out of the random sample)
        adapter.SetListings("london", new()
        {
            MakeListing("firm-a", "Firm A", "AB1 2CD", "london"),
        });
        var result2 = await service.RunAsync(new[] { "london" });

        // No new firms, no content changes → unchanged, not re-saved
        Assert.True(result2.WasUnchanged);
        Assert.Equal(result1.RunId, result2.RunId);

        // firm-b is NOT deleted — it remains in the stored history (only the first run is kept)
        var runs = await store.GetAllRunsAsync();
        Assert.Single(runs);
        Assert.Contains(runs[0].Listings, l => l.ProfileSlug == "firm-b");
    }

    // --- Pagination tests ---

    [Fact]
    public async Task RunAsync_Pagination_FetchesMultiplePages()
    {
        var (service, store, adapter) = CreateService();
        adapter.MaxPagesValue = 2;

        adapter.SetListingsMultiPage("london",
            new() { MakeListing("firm-a", "Firm A", "AB1 2CD", "london") },
            new() { MakeListing("firm-b", "Firm B", "EF3 4GH", "london") }
        );

        var result = await service.RunAsync(new[] { "london" });

        var runs = await store.GetAllRunsAsync();
        Assert.Single(runs);
        Assert.Equal(2, runs[0].Listings.Count);
    }

    [Fact]
    public async Task RunAsync_Pagination_DeduplicatesSameSlugAcrossPages()
    {
        var (service, store, adapter) = CreateService();
        adapter.MaxPagesValue = 2;

        // Same firm appears on both pages
        adapter.SetListingsMultiPage("london",
            new() { MakeListing("firm-a", "Firm A", "AB1 2CD", "london") },
            new() { MakeListing("firm-a", "Firm A", "AB1 2CD", "london") }
        );

        var result = await service.RunAsync(new[] { "london" });

        var runs = await store.GetAllRunsAsync();
        Assert.Single(runs);
        Assert.Single(runs[0].Listings); // deduped
    }

    /// <summary>Simple IHttpClientFactory implementation for testing.</summary>
    private class TestHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public TestHttpClientFactory(HttpMessageHandler handler) => _handler = handler;
        public HttpClient CreateClient(string name) => new(_handler);
    }
}
