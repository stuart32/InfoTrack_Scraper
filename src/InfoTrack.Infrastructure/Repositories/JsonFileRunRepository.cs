using System.Text.Json;
using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;

namespace InfoTrack.Infrastructure.Repositories;

public class JsonFileRunRepository : IRunRepository
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public JsonFileRunRepository(string filePath)
    {
        _filePath = filePath;
    }

    public async Task SaveRunAsync(ScrapeRun run, IReadOnlyList<ParsedListing> listings)
    {
        await _lock.WaitAsync();
        try
        {
            var runs = await ReadFileAsync();
            runs.Add(new StoredRun(run, listings));
            await WriteFileAsync(runs);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IReadOnlyList<StoredRun>> GetAllRunsAsync()
    {
        await _lock.WaitAsync();
        try
        {
            return await ReadFileAsync();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoredRun?> GetLatestRunAsync()
    {
        var runs = await GetAllRunsAsync();
        return runs.Count > 0 ? runs[^1] : null;
    }

    public async Task<StoredRun?> GetRunByIdAsync(string runId)
    {
        var runs = await GetAllRunsAsync();
        return runs.FirstOrDefault(r => r.Run.Id == runId);
    }

    private async Task<List<StoredRun>> ReadFileAsync()
    {
        if (!File.Exists(_filePath))
            return new List<StoredRun>();

        var json = await File.ReadAllTextAsync(_filePath);
        if (string.IsNullOrWhiteSpace(json))
            return new List<StoredRun>();

        return JsonSerializer.Deserialize<List<StoredRun>>(json, JsonOptions) ?? new List<StoredRun>();
    }

    private async Task WriteFileAsync(List<StoredRun> runs)
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(runs, JsonOptions);
        await File.WriteAllTextAsync(_filePath, json);
    }
}
