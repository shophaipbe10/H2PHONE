using Microsoft.AspNetCore.Mvc;
using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Services.Network;
using H2PHONE.Core.Services.WorkFlow;
using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Server.Services.Network;
using System.Diagnostics;
using System.Net;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/options")]
    public class OptionsController : ControllerBase
    {
        private readonly IModemAutoRebootSettings _modemAutoRebootSettings;
        private readonly IModemRebootService _modemRebootService;
        private readonly Ac1000FModemRebootService _modemLoginService;
        private readonly IRegPhoneSettings _regPhoneSettings;
        private readonly NamedCycleRunNowService _namedCycleRunNow;
        private readonly WorkflowCancellationService _workflowCancellation;

        public OptionsController(
            IModemAutoRebootSettings modemAutoRebootSettings,
            IModemRebootService modemRebootService,
            Ac1000FModemRebootService modemLoginService,
            IRegPhoneSettings regPhoneSettings,
            NamedCycleRunNowService namedCycleRunNow,
            WorkflowCancellationService workflowCancellation
        )
        {
            _modemAutoRebootSettings = modemAutoRebootSettings;
            _modemRebootService = modemRebootService;
            _modemLoginService = modemLoginService;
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

        [HttpPost("modem-reboot")]
        public async Task<IActionResult> RebootModem(CancellationToken cancellationToken)
        {
            ModemRebootResult result = await _modemRebootService.RebootAsync(cancellationToken);
            return Ok(new { success = result.Success, data = new { status = result.Status.ToString(), message = result.Message } });
        }

        [HttpPost("open-adb-cmd")]
        public IActionResult OpenAdbCmd()
        {
            IPAddress? remoteAddress = HttpContext.Connection.RemoteIpAddress;
            if (remoteAddress == null ||
                !(IPAddress.IsLoopback(remoteAddress) ||
                  (remoteAddress.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(remoteAddress.MapToIPv4()))))
                return StatusCode(403, new { success = false, message = "Chỉ có thể mở CMD từ máy chạy server." });

            if (!OperatingSystem.IsWindows())
                return BadRequest(new { success = false, message = "CMD chỉ hỗ trợ Windows." });

            string resourcesDirectory = Path.Combine(AppContext.BaseDirectory, "Resources");
            if (!System.IO.File.Exists(Path.Combine(resourcesDirectory, "adb.exe")))
                return NotFound(new { success = false, message = "Không tìm thấy adb.exe trong thư mục Resources." });

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/K cd /d \"{resourcesDirectory}\"",
                    WorkingDirectory = resourcesDirectory,
                    UseShellExecute = true
                });
                return Ok(new { success = true, data = true });
            }
            catch (Exception exception)
            {
                return StatusCode(500, new { success = false, message = $"Không thể mở CMD: {exception.Message}" });
            }
        }

        [HttpPost("modem-test-login")]
        public async Task<IActionResult> TestModemLogin([FromBody] ModemSettings request, CancellationToken cancellationToken)
        {
            ModemRebootResult result = await _modemLoginService.TestLoginAsync(request, cancellationToken);
            return Ok(new { success = result.Success, data = new { status = result.Status.ToString(), message = result.Message } });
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
