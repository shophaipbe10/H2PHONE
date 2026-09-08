using H2PHONE.Core.Services.WorkFlow;
using Microsoft.AspNetCore.Mvc;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/link-quota")]
    public sealed class LinkQuotaController : ControllerBase
    {
        private readonly LinkQuotaService _linkQuotaService;

        public LinkQuotaController(LinkQuotaService linkQuotaService)
        {
            _linkQuotaService = linkQuotaService;
        }

        [HttpGet]
        public async Task<IActionResult> GetDailyStatistics(
            [FromQuery] string? date = null,
            [FromQuery] string? mode = null,
            [FromQuery] string? runType = null
        )
        {
            try
            {
                return Ok(await _linkQuotaService.GetDailyStatisticsAsync(date, mode, runType));
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new { message = exception.Message });
            }
        }

        [HttpPut("target")]
        public async Task<IActionResult> UpdateTarget([FromBody] UpdateLinkQuotaTargetRequest request)
        {
            try
            {
                return Ok(await _linkQuotaService.UpdateTargetAsync(
                    request.Date,
                    request.RunType,
                    request.Url,
                    request.Target
                ));
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new { message = exception.Message });
            }
        }

        public sealed record UpdateLinkQuotaTargetRequest(
            string Date,
            string RunType,
            string Url,
            int Target
        );
    }
}
