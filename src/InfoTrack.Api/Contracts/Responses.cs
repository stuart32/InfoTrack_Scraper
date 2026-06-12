using InfoTrack.Core.Models;

namespace InfoTrack.Api.Contracts;

public record SolicitorsResponse(ScrapeRunDto Run, IReadOnlyList<Firm> Firms, ProspectReport Report);

public record ScrapeResponse(ScrapeRunDto Run, IReadOnlyList<Firm> Firms, ProspectReport Report, bool WasUnchanged);
