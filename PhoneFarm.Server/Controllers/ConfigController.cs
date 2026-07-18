using Microsoft.AspNetCore.Mvc;
using PhoneFarm.Core.Models.Config;
using PhoneFarm.Server.Services.Config;

namespace PhoneFarm.Server.Controllers
{
    [ApiController]
    [Route("api/config")]
    public class ConfigController : ControllerBase
    {
        private readonly ConfigManagerService
            _configManagerService;

        public ConfigController(
            ConfigManagerService configManagerService
        )
        {
            _configManagerService = configManagerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetConfig()
        {
            try
            {
                ConfigState config =
                    await _configManagerService
                        .GetConfigAsync();

                return Ok(new
                {
                    success = true,
                    data = config
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPut]
        public async Task<IActionResult> SaveConfig(
            [FromBody] ConfigState request
        )
        {
            try
            {
                ConfigState config =
                    await _configManagerService
                        .SaveConfigAsync(request);

                return Ok(new
                {
                    success = true,
                    message = "Lưu cấu hình thành công",
                    data = config
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost("proxy/device-configs")]
        public async Task<IActionResult>
            SaveProxyDeviceConfig(
                [FromBody] ProxyDeviceConfig request
            )
        {
            try
            {
                ProxyDeviceConfig result =
                    await _configManagerService
                        .SaveProxyDeviceConfigAsync(request);

                return Ok(new
                {
                    success = true,
                    message =
                        "Lưu cấu hình Proxy thiết bị thành công",
                    data = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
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
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpDelete(
            "proxy/device-configs/{id}"
        )]
        public async Task<IActionResult>
            DeleteProxyDeviceConfig(string id)
        {
            try
            {
                bool deleted =
                    await _configManagerService
                        .DeleteProxyDeviceConfigAsync(id);

                if (!deleted)
                {
                    return NotFound(new
                    {
                        success = false,
                        message =
                            "Không tìm thấy cấu hình Proxy thiết bị"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message =
                        "Xóa cấu hình Proxy thiết bị thành công"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}