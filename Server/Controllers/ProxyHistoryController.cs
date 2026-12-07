using H2.Server.Android.Services.Proxy;
using Microsoft.AspNetCore.Mvc;

namespace H2.Server.Controllers;

[ApiController]
[Route("api/proxy-history")]
public sealed class ProxyHistoryController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? date, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParseExact(date ?? DateTime.Now.ToString("yyyy-MM-dd"), "yyyy-MM-dd", out var selectedDate))
            return BadRequest(new { message = "Ngày không hợp lệ" });
        return Ok(await ProxyHistoryService.Default.GetByDateAsync(selectedDate, cancellationToken));
    }

    [HttpPost("retry-geo")]
    public async Task<IActionResult> RetryGeo([FromQuery] string? date, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var selectedDate))
            return BadRequest(new { message = "Ngày không hợp lệ" });
        await ProxyHistoryService.Default.RetryGeoLookupAsync(selectedDate, cancellationToken);
        return NoContent();
    }
}
