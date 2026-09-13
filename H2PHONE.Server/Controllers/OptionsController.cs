using Microsoft.AspNetCore.Mvc;
using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Services.Network;
using H2PHONE.Core.Services.WorkFlow;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/options")]
    public class OptionsController : ControllerBase
    {
        private readonly IModemAutoRebootSettings _modemAutoRebootSettings;
        private readonly IRegPhoneSettings _regPhoneSettings;
        private readonly NamedCycleRunNowService _namedCycleRunNow;
        private readonly WorkflowCancellationService _workflowCancellation;

        public OptionsController(
            IModemAutoRebootSettings modemAutoRebootSettings,
            IRegPhoneSettings regPhoneSettings,
            NamedCycleRunNowService namedCycleRunNow,
            WorkflowCancellationService workflowCancellation
        )
        {
            _modemAutoRebootSettings = modemAutoRebootSettings;
            _regPhoneSettings = regPhoneSettings;
            _namedCycleRunNow = namedCycleRunNow;
            _workflowCancellation = workflowCancellation;
        }

        [HttpGet("reg-phone")]
        public IActionResult GetRegPhone()
        {
            return Ok(new
            {
                success = true,
                data = new { enabled = _regPhoneSettings.IsEnabled }
            });
        }

        [HttpPut("reg-phone")]
        public IActionResult SetRegPhone([FromBody] SetRegPhoneRequest request)
        {
            _regPhoneSettings.SetEnabled(request.Enabled);
            if (!request.Enabled) _namedCycleRunNow.Clear();
            return Ok(new
            {
                success = true,
                data = new { enabled = _regPhoneSettings.IsEnabled }
            });
        }

        [HttpGet("reg-phone-run-now")]
        public IActionResult GetRegPhoneRunNow() => Ok(new
        {
            success = true,
            data = new { enabled = _namedCycleRunNow.IsEnabled }
        });

        [HttpPut("reg-phone-run-now")]
        public IActionResult SetRegPhoneRunNow([FromBody] SetRegPhoneRequest request)
        {
            if (request.Enabled)
                _namedCycleRunNow.Request(_workflowCancellation.GetRunningDeviceIds());
            else
                _namedCycleRunNow.Clear();
            return GetRegPhoneRunNow();
        }

        [HttpPut("reg-phone-run-now/devices")]
        public IActionResult RegisterRegPhoneRunNowDevices(
            [FromBody] RegisterRegPhoneRunNowDevicesRequest request
        )
        {
            _namedCycleRunNow.RegisterStartedDevices(request.DeviceIds ?? []);
            return GetRegPhoneRunNow();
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
    public sealed record SetRegPhoneRequest(bool Enabled);
    public sealed record RegisterRegPhoneRunNowDevicesRequest(List<string>? DeviceIds);
}
