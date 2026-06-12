using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Repositories;

namespace InfoTrack.Tests.Services;

public class InMemoryRunRepositoryTests
{
    [Fact]
    public async Task SaveAndRetrieve_RoundTrips()
    {
        var store = new InMemoryRunRepository();
        var (run, listings) = MakeRunData("run-1");

        await store.SaveRunAsync(run, listings);
        var latest = await store.GetLatestRunAsync();

        Assert.NotNull(latest);
        Assert.Equal("run-1", latest.Run.Id);
        Assert.Equal(2, latest.Listings.Count);
    }

    [Fact]
    public async Task GetLatest_ReturnsLastAdded()
    {
        var store = new InMemoryRunRepository();
        await store.SaveRunAsync(MakeRunData("run-1").Run, MakeRunData("run-1").Listings);
        await store.SaveRunAsync(MakeRunData("run-2").Run, MakeRunData("run-2").Listings);

        var latest = await store.GetLatestRunAsync();
        Assert.Equal("run-2", latest!.Run.Id);
    }

    [Fact]
    public async Task GetLatest_EmptyStore_ReturnsNull()
    {
        var store = new InMemoryRunRepository();
        Assert.Null(await store.GetLatestRunAsync());
    }

    [Fact]
    public async Task GetAll_ReturnsAllRuns()
    {
        var store = new InMemoryRunRepository();
        await store.SaveRunAsync(MakeRunData("run-1").Run, MakeRunData("run-1").Listings);
        await store.SaveRunAsync(MakeRunData("run-2").Run, MakeRunData("run-2").Listings);

        var all = await store.GetAllRunsAsync();
        Assert.Equal(2, all.Count);
    }

    private static (ScrapeRun Run, List<ParsedListing> Listings) MakeRunData(string id)
    {
        var run = new ScrapeRun
        {
            Id = id,
            StartedAt = DateTimeOffset.UtcNow,
            Locations = new[] { "london" },
            Sources = new[] { "solicitors.com" }
        };
        var listings = new List<ParsedListing>
        {
            new()
            {
                Name = "Test Firm A", ProfileSlug = "test-firm-a",
                Address = "1 Test St, London, AB1 2CD", Postcode = "AB1 2CD",
                Location = "london", Source = "solicitors.com"
            },
            new()
            {
                Name = "Test Firm B", ProfileSlug = "test-firm-b",
                Address = "2 Test St, London, EF3 4GH", Postcode = "EF3 4GH",
                Location = "london", Source = "solicitors.com"
            }
        };
        return (run, listings);
    }
}

public class JsonFileRunRepositoryTests : IDisposable
{
    private readonly string _tempFile;
    private readonly JsonFileRunRepository _store;

    public JsonFileRunRepositoryTests()
    {
        _tempFile = Path.Combine(Path.GetTempPath(), $"infotrack-test-{Guid.NewGuid():N}.json");
        _store = new JsonFileRunRepository(_tempFile);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }

    [Fact]
    public async Task SaveAndRetrieve_PersistsToFile()
    {
        var run = MakeRun("run-1");
        var listings = MakeListings();

        await _store.SaveRunAsync(run, listings);

        Assert.True(File.Exists(_tempFile));
        var json = await File.ReadAllTextAsync(_tempFile);
        Assert.Contains("test-firm-a", json);
    }

    [Fact]
    public async Task AppendOnly_PreservesOlderRuns()
    {
        await _store.SaveRunAsync(MakeRun("run-1"), MakeListings());
        await _store.SaveRunAsync(MakeRun("run-2"), MakeListings());

        var all = await _store.GetAllRunsAsync();
        Assert.Equal(2, all.Count);
        Assert.Equal("run-1", all[0].Run.Id);
        Assert.Equal("run-2", all[1].Run.Id);
    }

    [Fact]
    public async Task GetLatest_FromFile_ReturnsLast()
    {
        await _store.SaveRunAsync(MakeRun("run-1"), MakeListings());
        await _store.SaveRunAsync(MakeRun("run-2"), MakeListings());

        var freshStore = new JsonFileRunRepository(_tempFile);
        var latest = await freshStore.GetLatestRunAsync();
        Assert.Equal("run-2", latest!.Run.Id);
    }

    [Fact]
    public async Task EmptyFile_ReturnsNull()
    {
        var latest = await _store.GetLatestRunAsync();
        Assert.Null(latest);
    }

    private static ScrapeRun MakeRun(string id) => new()
    {
        Id = id,
        StartedAt = DateTimeOffset.UtcNow,
        Locations = new[] { "london" },
        Sources = new[] { "solicitors.com" }
    };

    private static List<ParsedListing> MakeListings() => new()
    {
        new()
        {
            Name = "Test Firm A", ProfileSlug = "test-firm-a",
            Address = "1 Test St, AB1 2CD", Postcode = "AB1 2CD",
            Location = "london", Source = "solicitors.com"
        }
    };
}
