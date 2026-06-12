using InfoTrack.Api.Contracts;
using InfoTrack.Core.Interfaces;
using InfoTrack.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;

namespace InfoTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScrapeController : ControllerBase
{
    private readonly ScrapeService _scrapeService;
    private readonly ISolicitorService _service;

    public ScrapeController(ScrapeService scrapeService, ISolicitorService service)
    {
        _scrapeService = scrapeService;
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Scrape([FromQuery] string? locations)
    {
        var locationList = ParseLocations(locations);
        if (locationList.Length == 0)
            return BadRequest(new { error = "Specify at least one location, e.g. ?locations=london,leeds" });

        var scrapeResult = await _scrapeService.RunAsync(locationList);

        var result = await _service.GetFirmsAsync(locationList);
        if (result is null)
            return StatusCode(500, new { error = "Scrape completed but no data found" });

        return Ok(new ScrapeResponse(
            ScrapeRunDto.From(result.Run), result.Firms, result.Report, scrapeResult.WasUnchanged));
    }

    private static string[] ParseLocations(string? locations) =>
        string.IsNullOrWhiteSpace(locations)
            ? Array.Empty<string>()
            : locations
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(l => l.ToLowerInvariant())
                .ToArray();
}
