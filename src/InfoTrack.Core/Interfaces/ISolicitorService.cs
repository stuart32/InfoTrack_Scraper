using InfoTrack.Core.Models;

namespace InfoTrack.Core.Interfaces;

public interface ISolicitorService
{
    Task<SolicitorQueryResult?> GetFirmsAsync(string[]? locations = null, string? runId = null);
    Task<IReadOnlyList<ScrapeRun>> GetRunsAsync();
    Task<IReadOnlyList<RunTrendPoint>> GetRunTrendAsync();
}

public record SolicitorQueryResult(ScrapeRun Run, IReadOnlyList<Firm> Firms, ProspectReport Report);
