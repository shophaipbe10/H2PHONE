using Microsoft.AspNetCore.Mvc;
using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Services.Network;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/options")]
    public class OptionsController : ControllerBase
    {
        private readonly IModemAutoRebootSettings _modemAutoRebootSettings;

        public OptionsController(
            IModemAutoRebootSettings modemAutoRebootSettings
        )
        {
            _modemAutoRebootSettings = modemAutoRebootSettings;
        }

        [HttpGet("modem-auto-reboot")]
        public IActionResult GetModemAutoReboot()
        {
            return Ok(new
            {
                success = true,
                data = new { enabled = _modemAutoRebootSettings.IsEnabled }
            });
        }

        [HttpPut("modem-auto-reboot")]
        public IActionResult SetModemAutoReboot(
            [FromBody] SetModemAutoRebootRequest request
        )
        {
            _modemAutoRebootSettings.SetEnabled(request.Enabled);
            return Ok(new
            {
                success = true,
                data = new { enabled = _modemAutoRebootSettings.IsEnabled }
            });
        }

        [HttpGet("countries")]
        public IActionResult GetCountries()
        {
            try
            {
                return Ok(new
                {
                    success = true,
                    data = CarrierOptionService.GetCountries()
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

        [HttpGet("carriers")]
        public IActionResult GetCarriers([FromQuery] string countryCode)
        {
            try
            {
                if (string.IsNullOrEmpty(countryCode))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Thiếu countryCode"
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = CarrierOptionService.GetCarriersByCountry(countryCode)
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
    }

    public sealed record SetModemAutoRebootRequest(bool Enabled);
}
