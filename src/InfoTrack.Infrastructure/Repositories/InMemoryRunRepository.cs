using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;

namespace InfoTrack.Infrastructure.Repositories;

public class InMemoryRunRepository : IRunRepository
{
    private readonly List<StoredRun> _runs = new();

    public Task SaveRunAsync(ScrapeRun run, IReadOnlyList<ParsedListing> listings)
    {
        _runs.Add(new StoredRun(run, listings));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<StoredRun>> GetAllRunsAsync()
    {
        return Task.FromResult<IReadOnlyList<StoredRun>>(_runs.AsReadOnly());
    }

    public Task<StoredRun?> GetLatestRunAsync()
    {
        var latest = _runs.Count > 0 ? _runs[^1] : null;
        return Task.FromResult(latest);
    }

    public Task<StoredRun?> GetRunByIdAsync(string runId)
    {
        var run = _runs.FirstOrDefault(r => r.Run.Id == runId);
        return Task.FromResult(run);
    }
}
