using InfoTrack.Core.Interfaces;
using InfoTrack.Core.Models;
using InfoTrack.Infrastructure.Services;

namespace InfoTrack.Infrastructure.Services;

public class SolicitorService : ISolicitorService
{
    private readonly IRunRepository _runRepository;
    private readonly IFirmRepository _firmRepository;
    private readonly ReportDeriver _reportDeriver;
    private readonly RunTrendDeriver _trendDeriver;

    public SolicitorService(IRunRepository runRepository, IFirmRepository firmRepository, ReportDeriver reportDeriver, RunTrendDeriver trendDeriver)
    {
        _runRepository = runRepository;
        _firmRepository = firmRepository;
        _reportDeriver = reportDeriver;
        _trendDeriver = trendDeriver;
    }

    public async Task<SolicitorQueryResult?> GetFirmsAsync(string[]? locations = null, string? runId = null)
    {
        var set = await _firmRepository.GetFirmsAsync(locations, runId);
        if (set is null)
            return null;

        var report = _reportDeriver.Derive(set.Firms);
        return new SolicitorQueryResult(set.Run, set.Firms, report);
    }

    public async Task<IReadOnlyList<ScrapeRun>> GetRunsAsync()
    {
        var allRuns = await _runRepository.GetAllRunsAsync();
        return allRuns.Select(r => r.Run).ToList();
    }

    public async Task<IReadOnlyList<RunTrendPoint>> GetRunTrendAsync()
    {
        var allRuns = await _runRepository.GetAllRunsAsync();
        return _trendDeriver.Derive(allRuns);
    }
}
