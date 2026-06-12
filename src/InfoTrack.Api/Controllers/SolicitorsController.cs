using InfoTrack.Api.Contracts;
using InfoTrack.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InfoTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SolicitorsController : ControllerBase
{
    private readonly ISolicitorService _service;

    public SolicitorsController(ISolicitorService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? locations, [FromQuery] string? runId)
    {
        var locationList = string.IsNullOrWhiteSpace(locations)
            ? null
            : locations.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(l => l.ToLowerInvariant())
                .ToArray();

        var result = await _service.GetFirmsAsync(locationList, runId);
        if (result is null)
            return Ok(new { message = "No scrape runs found. Use POST /api/scrape to fetch data." });

        return Ok(new SolicitorsResponse(ScrapeRunDto.From(result.Run), result.Firms, result.Report));
    }

    [HttpGet("runs")]
    public async Task<IActionResult> GetRuns()
    {
        var runs = await _service.GetRunsAsync();
        return Ok(runs.Select(ScrapeRunDto.From).ToList());
    }

    [HttpGet("trend")]
    public async Task<IActionResult> GetTrend()
    {
        var trend = await _service.GetRunTrendAsync();
        return Ok(trend);
    }
}
