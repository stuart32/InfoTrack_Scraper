using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Infrastructure.Repositories;

/// <summary>
/// Builds firms and branches from the stored runs on read.
/// </summary>
public class DerivedFirmRepository : IFirmRepository
{
    private readonly IRunRepository _runRepository;
    private readonly ListingDeriver _listingDeriver;
    private readonly FirmDeriver _firmDeriver;

    public DerivedFirmRepository(IRunRepository runRepository, ListingDeriver listingDeriver, FirmDeriver firmDeriver)
    {
        _runRepository = runRepository;
        _listingDeriver = listingDeriver;
        _firmDeriver = firmDeriver;
    }

    public async Task<FirmSet?> GetFirmsAsync(string[]? locations = null, string? runId = null)
    {
        var allRuns = await _runRepository.GetAllRunsAsync();
        if (allRuns.Count == 0)
            return null;

        // Target run: the requested one, or the latest.
        var targetRun = runId is not null
            ? allRuns.FirstOrDefault(r => r.Run.Id == runId)
            : allRuns[^1];
        if (targetRun is null)
            return null;

        var targetIndex = allRuns.ToList().FindIndex(r => r.Run.Id == targetRun.Run.Id);

        var cumulativeListings = _listingDeriver.Derive(allRuns.Take(targetIndex + 1).ToList());

        // Listings from earlier runs, used to flag firms first seen in this run.
        var priorListings = targetIndex > 0
            ? allRuns.Take(targetIndex).SelectMany(r => r.Listings).ToList()
            : null;

        var firms = _firmDeriver.Derive(cumulativeListings, targetRun.Run, locations, priorListings);

        return new FirmSet(targetRun.Run, firms);
    }
}
