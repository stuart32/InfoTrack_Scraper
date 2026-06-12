using InfoTrack.Core.Models;

namespace InfoTrack.Core.Interfaces;

public interface IFirmRepository
{
    /// <summary>Firms (with branches) for the target run, or the latest run when runId is null. Null if no data.</summary>
    Task<FirmSet?> GetFirmsAsync(string[]? locations = null, string? runId = null);
}

public record FirmSet(ScrapeRun Run, IReadOnlyList<Firm> Firms);
