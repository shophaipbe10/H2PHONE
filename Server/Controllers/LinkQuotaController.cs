using H2.Android.Core.Services.WorkFlow;
using H2.Android.Core.Services.ProviderConfig;
using Microsoft.AspNetCore.Mvc;

namespace H2.Server.Controllers
{
    [ApiController]
    [Route("api/link-quota")]
    public sealed class LinkQuotaController : ControllerBase
    {
        private readonly LinkQuotaService _linkQuotaService;
        private readonly ProviderConfigService _providerConfigService;

        public LinkQuotaController(LinkQuotaService linkQuotaService, ProviderConfigService providerConfigService)
        {
            _linkQuotaService = linkQuotaService;
            _providerConfigService = providerConfigService;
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
                if (string.Equals(runType, "login", StringComparison.OrdinalIgnoreCase))
                {
                    var loginDate = date ?? DateTime.Now.ToString("yyyy-MM-dd");
                    return Ok(await _linkQuotaService.GetLoginStatisticsAsync(loginDate));
                }
                var statistics = await _linkQuotaService.GetDailyStatisticsAsync(date, mode, runType);
                var config = await _providerConfigService.GetProviderConfigAsync();
                var preferredSetName = statistics.RunType == "no_reg" ? "NO_REG" : "REG";
                var codesByValue = config.CodeConfigs
                    .SelectMany(codeSet => codeSet.Codes.Select(code => new { Code = code, SetName = codeSet.Name }))
                    .GroupBy(item => item.Code.Value.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group =>
                    {
                        var preferred = group.Where(item =>
                            string.Equals(item.SetName, preferredSetName, StringComparison.OrdinalIgnoreCase)).ToList();
                        return preferred.Count > 0 ? preferred : group.ToList();
                    }, StringComparer.OrdinalIgnoreCase);
                var visibleLinks = statistics.Links
                    .Where(link => !codesByValue.TryGetValue(link.Url, out var codes) || codes.Any(item => item.Code.Enabled))
                    .Select(link => link with
                    {
                        Tag = codesByValue.TryGetValue(link.Url, out var codes)
                            ? codes.FirstOrDefault(item => item.Code.Enabled && !string.IsNullOrWhiteSpace(item.Code.Tag))?.Code.Tag
                            : null
                    })
                    .ToList();

                return Ok(statistics with
                {
                    TotalLinks = visibleLinks.Count,
                    TotalTarget = visibleLinks.Sum(link => link.Target),
                    TotalCompleted = visibleLinks.Sum(link => link.Completed),
                    TotalReserved = visibleLinks.Sum(link => link.Reserved),
                    TotalRemaining = visibleLinks.Sum(link => link.Remaining),
                    Links = visibleLinks
                });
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
                if (string.Equals(request.RunType, "login", StringComparison.OrdinalIgnoreCase))
                {
                    return Ok(await _linkQuotaService.UpdateLoginTargetAsync(
                        request.Date, request.Url, request.Target));
                }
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
