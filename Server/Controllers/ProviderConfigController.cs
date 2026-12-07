using H2.Server.Android.Models.ProviderConfig;
using H2.Server.Android.Services.ProviderConfig;
using Microsoft.AspNetCore.Mvc;

namespace H2.Server.Controllers
{
    [ApiController]
    [Route("api/provider-config")]
    public sealed class ProviderConfigController : ControllerBase
    {
        private readonly ProviderConfigManagerService
            _providerConfigManagerService;

        public ProviderConfigController(
            ProviderConfigManagerService providerConfigManagerService
        )
        {
            _providerConfigManagerService =
                providerConfigManagerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetProviderConfig()
        {
            try
            {
                ProviderConfig config =
                    await _providerConfigManagerService
                        .GetProviderConfigAsync();

                return Ok(new
                {
                    success = true,
                    data = config
                });
            }
            catch (Exception exception)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }

        [HttpPut]
        public async Task<IActionResult> SaveProviderConfig(
            [FromBody] ProviderConfig request
        )
        {
            try
            {
                ProviderConfig config =
                    await _providerConfigManagerService
                        .SaveProviderConfigAsync(request);

                return Ok(new
                {
                    success = true,
                    message =
                        "Lưu cấu hình Provider thành công",
                    data = config
                });
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }

        [HttpGet("balances")]
        public async Task<IActionResult> GetProviderBalances(
            CancellationToken cancellationToken
        )
        {
            try
            {
                List<ProviderBalance> balances =
                    await _providerConfigManagerService
                        .GetProviderBalancesAsync(cancellationToken);

                return Ok(new
                {
                    success = true,
                    data = balances
                });
            }
            catch (OperationCanceledException)
            {
                return StatusCode(499);
            }
            catch (Exception exception)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }

        [HttpPost("proxy/providers")]
        public async Task<IActionResult>
            SaveProxyProvider(
                [FromBody] ProxyProvider request
            )
        {
            try
            {
                ProxyProvider provider =
                    await _providerConfigManagerService
                        .SaveProxyProviderAsync(request);

                return Ok(new
                {
                    success = true,
                    message =
                        "Lưu Proxy Provider thành công",
                    data = provider
                });
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }

        [HttpPost("gmail/providers")]
        public async Task<IActionResult>
            SaveGmailProvider(
                [FromBody] GmailProvider request
            )
        {
            try
            {
                GmailProvider provider =
                    await _providerConfigManagerService
                        .SaveGmailProviderAsync(request);

                return Ok(new
                {
                    success = true,
                    message =
                        "Lưu Gmail Provider thành công",
                    data = provider
                });
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }

        [HttpPost("phone/providers")]
        public async Task<IActionResult>
            SavePhoneProvider(
                [FromBody] PhoneProvider request
            )
        {
            try
            {
                PhoneProvider provider =
                    await _providerConfigManagerService
                        .SavePhoneProviderAsync(request);

                return Ok(new
                {
                    success = true,
                    message =
                        "Lưu Phone Provider thành công",
                    data = provider
                });
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }

        [HttpDelete(
            "{configType}/providers/{providerId}"
        )]
        public async Task<IActionResult> DeleteProvider(
            string configType,
            string providerId
        )
        {
            try
            {
                bool deleted =
                    await _providerConfigManagerService
                        .DeleteProviderAsync(
                            configType,
                            providerId
                        );

                if (!deleted)
                {
                    return NotFound(new
                    {
                        success = false,
                        message =
                            "Không tìm thấy Provider"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message =
                        "Xóa Provider thành công"
                });
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    success = false,
                    message = exception.Message
                });
            }
        }
    }
}
