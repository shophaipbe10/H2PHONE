using H2PHONE.Core.Models.Proxy;
using H2PHONE.Core.Requests.Proxy;
using H2PHONE.Server.Services.Proxy;
using Microsoft.AspNetCore.Mvc;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/proxy")]
    public sealed class ProxyController : ControllerBase
    {
        private readonly ProxyManagerService
            _proxyManagerService;

        public ProxyController(
            ProxyManagerService proxyManagerService
        )
        {
            _proxyManagerService =
                proxyManagerService;
        }

        [HttpGet]
        public async Task<ActionResult<
            List<ProxyDeviceConfig>
        >> GetAllAsync()
        {
            try
            {
                List<ProxyDeviceConfig> result =
                    await _proxyManagerService
                        .GetAllAsync();

                return Ok(result);
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    message =
                        exception.Message
                });
            }
        }

        [HttpPost]
        public async Task<ActionResult<
            ProxyDeviceConfig
        >> SaveAsync(
            [FromBody]
            SaveProxyDeviceConfigRequest request
        )
        {
            try
            {
                ProxyDeviceConfig result =
                    await _proxyManagerService
                        .SaveAsync(request);

                return Ok(result);
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    message =
                        exception.Message
                });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(
            string id
        )
        {
            try
            {
                bool deleted =
                    await _proxyManagerService
                        .DeleteAsync(id);

                if (!deleted)
                {
                    return NotFound(new
                    {
                        message =
                            "Không tìm thấy cấu hình Proxy"
                    });
                }

                return Ok(new
                {
                    success = true
                });
            }
            catch (Exception exception)
            {
                return BadRequest(new
                {
                    message =
                        exception.Message
                });
            }
        }
    }
}
