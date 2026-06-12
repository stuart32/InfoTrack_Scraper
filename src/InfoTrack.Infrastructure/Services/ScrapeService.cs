using System.Collections.Concurrent;
using System.Diagnostics;
using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Core.Services;
using Microsoft.Extensions.Logging;

namespace InfoTrack.Infrastructure.Services;

public class ScrapeService
{
    private readonly IEnumerable<ISiteAdapter> _adapters;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IRunRepository _runRepository;
    private readonly ListingDeriver _listingDeriver;
    private readonly ILogger<ScrapeService> _logger;

    private const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
    private const int DefaultMaxConcurrency = 4;

    public ScrapeService(
        IEnumerable<ISiteAdapter> adapters,
        IHttpClientFactory httpClientFactory,
        IRunRepository runRepository,
        ListingDeriver listingDeriver,
        ILogger<ScrapeService> logger)
    {
        _adapters = adapters;
        _httpClientFactory = httpClientFactory;
        _runRepository = runRepository;
        _listingDeriver = listingDeriver;
        _logger = logger;
    }

    /// <summary>
    /// Run a scrape across all adapters and locations.
    /// Returns (runId, wasUnchanged). If the scraped data is identical to the latest run,
    /// no new run is saved and wasUnchanged = true.
    /// </summary>
    public async Task<ScrapeResult> RunAsync(string[] locations, int maxConcurrency = DefaultMaxConcurrency)
    {
        _logger.LogInformation("Scrape starting: {LocationCount} location(s) [{Locations}]",
            locations.Length, string.Join(", ", locations));

        var run = new ScrapeRun
        {
            Id = Guid.NewGuid().ToString("N"),
            StartedAt = DateTimeOffset.UtcNow,
            Locations = locations,
            Sources = _adapters.Select(a => a.Name).ToArray()
        };

        var allListings = new ConcurrentBag<ParsedListing>();
        var segments = new ConcurrentBag<ScrapeRunSegment>();

        // Each adapter runs concurrently; a per-adapter semaphore caps requests to its host.
        var adapterTasks = _adapters.Select(async adapter =>
        {
            var semaphore = new SemaphoreSlim(maxConcurrency);

            var tasks = locations.Select(async location =>
            {
                await semaphore.WaitAsync();
                try
                {
                    await FetchLocation(adapter, location, allListings, segments);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
        });

        await Task.WhenAll(adapterTasks);

        var hashedListings = allListings
            .Select(ContentHasher.WithHash)
            .ToList();

        run.Segments.AddRange(segments.OrderBy(s => s.Location));
        run.TotalFound = hashedListings.Count;
        run.CompletedAt = DateTimeOffset.UtcNow;

        var priorRuns = await _runRepository.GetAllRunsAsync();
        if (priorRuns.Count > 0)
        {
            var priorListings = _listingDeriver.Derive(priorRuns);

            var changeStats = ComputeChangeStats(hashedListings, priorListings);
            run.AddedCount = changeStats.Added;
            run.ChangedCount = changeStats.Changed;
            run.RemovedCount = 0;
            run.UnchangedCount = changeStats.Unchanged;

            // Nothing new or changed — don't save a duplicate run.
            if (changeStats.Added == 0 && changeStats.Changed == 0)
            {
                var latest = priorRuns[^1];
                _logger.LogInformation("Scrape unchanged ({TotalFound} listings, no new/changed); not saved", run.TotalFound);
                return new ScrapeResult(latest.Run.Id, WasUnchanged: true);
            }
        }

        await _runRepository.SaveRunAsync(run, hashedListings);
        _logger.LogInformation("Scrape {RunId} saved: {TotalFound} listings (+{Added} new, ~{Changed} changed)",
            run.Id, run.TotalFound, run.AddedCount, run.ChangedCount);

        // Firms and branches are derived on read. When persisting them to a database instead,
        // materialise here once the run is saved and upsert via the firm repository.
        return new ScrapeResult(run.Id, WasUnchanged: false);
    }

    private async Task FetchLocation(
        ISiteAdapter adapter,
        string location,
        ConcurrentBag<ParsedListing> allListings,
        ConcurrentBag<ScrapeRunSegment> segments)
    {
        var sw = Stopwatch.StartNew();
        string? error = null;
        int count = 0;

        try
        {
            var seenSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int page = 1; page <= adapter.MaxPages; page++)
            {
                if (page > 1)
                    await Task.Delay(adapter.ThrottleMs);

                var url = adapter.BuildSearchUrl(location, page);
                var html = await FetchAsync(url);
                var parsedPage = adapter.Parse(html, location);

                foreach (var listing in parsedPage.Listings)
                {
                    if (seenSlugs.Add(listing.ProfileSlug))
                    {
                        allListings.Add(listing);
                        count++;
                    }
                }

                // Stop early if no results (e.g. past last real page)
                if (parsedPage.Listings.Count == 0)
                    break;
            }
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }

        sw.Stop();
        if (error is null)
            _logger.LogInformation("Scraped {Source}/{Location}: {Count} listings in {Ms}ms",
                adapter.Name, location, count, sw.ElapsedMilliseconds);
        else
            _logger.LogWarning("Scrape failed for {Source}/{Location}: {Error}",
                adapter.Name, location, error);

        segments.Add(new ScrapeRunSegment
        {
            Source = adapter.Name,
            Location = location,
            Count = count,
            Duration = sw.Elapsed,
            Error = error
        });
    }

    private async Task<string> FetchAsync(Uri url, int retries = 1)
    {
        var client = _httpClientFactory.CreateClient("Scraper");

        for (var attempt = 0; attempt <= retries; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.UserAgent.ParseAdd(UserAgent);

                using var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
            catch (HttpRequestException ex) when (attempt < retries && IsTransient(ex))
            {
                await Task.Delay(1000 * (attempt + 1));
            }
        }

        throw new InvalidOperationException($"Failed to fetch {url} after {retries + 1} attempts");
    }

    private static bool IsTransient(HttpRequestException ex)
    {
        return ex.StatusCode is null
            || (int)ex.StatusCode >= 500;
    }

    /// <summary>
    /// Compare current scrape against prior run's listings to compute change stats.
    /// Uses listing key (Source|Slug|Location) for matching, content hash for change detection.
    /// </summary>
    private static ChangeStats ComputeChangeStats(
        IReadOnlyList<ParsedListing> current,
        IReadOnlyList<ParsedListing> prior)
    {
        // Build lookup: listingKey → contentHash for prior run
        var priorMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in prior)
        {
            var key = ListingKey.For(l);
            // ContentHash may be null for runs before this feature — treat as "always different"
            priorMap.TryAdd(key, l.ContentHash ?? "");
        }

        int added = 0, changed = 0, unchanged = 0;

        var currentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in current)
        {
            var key = ListingKey.For(l);
            currentKeys.Add(key);

            if (!priorMap.TryGetValue(key, out var priorHash))
            {
                added++;
            }
            else if (string.IsNullOrEmpty(priorHash) || priorHash != l.ContentHash)
            {
                changed++;
            }
            else
            {
                unchanged++;
            }
        }

        // Removed = keys in prior that aren't in current
        var removed = priorMap.Keys.Count(k => !currentKeys.Contains(k));

        return new ChangeStats(added, changed, removed, unchanged);
    }
}

public record ScrapeResult(string RunId, bool WasUnchanged);

internal record ChangeStats(int Added, int Changed, int Removed, int Unchanged);
