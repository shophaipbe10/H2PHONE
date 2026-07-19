using H2PHONE.Core.Models.Config;
using H2PHONE.Server.Services.Config;
using Microsoft.AspNetCore.Mvc;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/config")]
    public sealed class ConfigController : ControllerBase
    {
        private readonly ConfigManagerService
            _configManagerService;

        public ConfigController(
            ConfigManagerService configManagerService
        )
        {
            _configManagerService =
                configManagerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetConfig()
        {
            try
            {
                ProviderConfig config =
                    await _configManagerService
                        .GetConfigAsync();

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
        public async Task<IActionResult> SaveConfig(
            [FromBody] ProviderConfig request
        )
        {
            try
            {
                ProviderConfig config =
                    await _configManagerService
                        .SaveConfigAsync(request);

                return Ok(new
                {
                    success = true,
                    message =
                        "Lưu cấu hình thành công",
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

        [HttpPost("proxy/providers")]
        public async Task<IActionResult>
            SaveProxyProvider(
                [FromBody] ProxyProvider request
            )
        {
            try
            {
                ProxyProvider provider =
                    await _configManagerService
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
                    await _configManagerService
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
                    await _configManagerService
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
                    await _configManagerService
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