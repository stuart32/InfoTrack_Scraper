using InfoTrack.Core.Models;

namespace InfoTrack.Core.Interfaces;

public interface IRunRepository
{
    Task SaveRunAsync(ScrapeRun run, IReadOnlyList<ParsedListing> listings);
    Task<IReadOnlyList<StoredRun>> GetAllRunsAsync();
    Task<StoredRun?> GetLatestRunAsync();
    Task<StoredRun?> GetRunByIdAsync(string runId);
}

public record StoredRun(ScrapeRun Run, IReadOnlyList<ParsedListing> Listings);
