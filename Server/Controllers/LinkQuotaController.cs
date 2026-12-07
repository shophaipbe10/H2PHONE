using H2.Server.Android.Services.Workflow;
using H2.Server.Android.Services.ProviderConfig;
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
                var codeSetsById = config.CodeConfigs.ToDictionary(
                    item => item.Id, item => item, StringComparer.OrdinalIgnoreCase);
                var allCodesByValue = config.CodeConfigs
                    .SelectMany(codeSet => codeSet.Codes)
                    .GroupBy(code => code.Value.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
                List<H2.Server.Android.Models.ProviderConfig.CodeSetItem> ResolveCodes(
                    LinkQuotaService.LinkStatistics link)
                {
                    if (!string.IsNullOrWhiteSpace(link.CodeConfigId) &&
                        codeSetsById.TryGetValue(link.CodeConfigId, out var selectedSet))
                        return selectedSet.Codes.Where(code => string.Equals(
                            code.Value.Trim(), link.Url, StringComparison.OrdinalIgnoreCase)).ToList();
                    return allCodesByValue.GetValueOrDefault(link.Url) ?? [];
                }
                var visibleLinks = statistics.Links
                    .Where(link =>
                    {
                        var codes = ResolveCodes(link);
                        return codes.Count == 0 || codes.Any(code => code.Enabled);
                    })
                    .Select(link =>
                    {
                        var codes = ResolveCodes(link);
                        return link with
                        {
                            Tag = codes.FirstOrDefault(code => code.Enabled &&
                                !string.IsNullOrWhiteSpace(code.Tag))?.Tag
                        };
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
