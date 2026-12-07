using Microsoft.AspNetCore.Mvc;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Requests.Devices;
using H2.Server.Android.Services.Adb;
using H2.Server.Android.Services.Devices;
using H2.Server.Requests.Devices;
using H2.Server.Services.Devices;

namespace H2.Server.Controllers
{
    [ApiController]
    [Route("api/devices")]
    public class DevicesController : ControllerBase
    {
        private readonly DeviceManagerService _deviceManager;
        private readonly DeviceCommandService _deviceCommandService;
        private readonly DeviceMirrorService _deviceMirrorService;

        public DevicesController(DeviceManagerService deviceManager, DeviceCommandService deviceCommandService, DeviceMirrorService deviceMirrorService)
        {
            _deviceManager = deviceManager;
            _deviceCommandService = deviceCommandService;
            _deviceMirrorService = deviceMirrorService;
        }

        [HttpPost("{deviceId}/mirror/control")]
        public async Task<IActionResult> MirrorControl(string deviceId, [FromBody] MirrorControlRequest request, CancellationToken cancellationToken)
        {
            if (_deviceManager.GetDevice(deviceId) == null) return NotFound(new { success = false, message = "Không tìm thấy thiết bị" });
            try { await _deviceMirrorService.ControlAsync(deviceId, request.Action, request.X, request.Y, request.X2, request.Y2, request.Duration, request.KeyCode, request.Text, cancellationToken); return Ok(new { success = true }); }
            catch (Exception error) { return BadRequest(new { success = false, message = error.Message }); }
        }

        [HttpPost("{deviceId}/command")]
        public async Task<IActionResult> RunCommand(
            string deviceId,
            [FromBody] RunDeviceCommandRequest request,
            CancellationToken cancellationToken
        )
        {
            try
            {
                if (_deviceManager.GetDevice(deviceId) == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thiết bị", deviceId });

                string output = await _deviceCommandService.RunAsync(
                    deviceId,
                    request.Command,
                    cancellationToken
                );

                return Ok(new { success = true, data = new { deviceId, output } });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("{deviceId}/wallpaper")]
        public async Task<IActionResult> OpenWallpaperPicker(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            try
            {
                if (_deviceManager.GetDevice(deviceId) == null)
                    return NotFound(new { success = false, message = "Không tìm thấy thiết bị", deviceId });

                string wallpaperPath = Path.Combine(
                    AppContext.BaseDirectory,
                    "Resources",
                    "Wallpapers",
                    "anhnen.jpg"
                );
                string output = await _deviceCommandService.OpenWallpaperPickerAsync(
                    deviceId,
                    wallpaperPath,
                    cancellationToken
                );

                return Ok(new { success = true, data = new { deviceId, output } });
            }
            catch (FileNotFoundException ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [RequestSizeLimit(1_073_741_824)]
        [RequestFormLimits(MultipartBodyLengthLimit = 1_073_741_824)]
        [HttpPost("{deviceId}/install-apk")]
        public async Task<IActionResult> InstallApk(
            string deviceId,
            [FromForm] IFormFile file,
            CancellationToken cancellationToken
        )
        {
            if (_deviceManager.GetDevice(deviceId) == null)
                return NotFound(new { success = false, message = "Không tìm thấy thiết bị", deviceId });

            if (file == null || file.Length == 0)
                return BadRequest(new { success = false, message = "Vui lòng chọn file APK." });

            if (!string.Equals(Path.GetExtension(file.FileName), ".apk", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { success = false, message = "File đã chọn không phải APK." });

            string temporaryApkPath = Path.Combine(Path.GetTempPath(), $"h2phone-{Guid.NewGuid():N}.apk");
            try
            {
                await using (FileStream stream = System.IO.File.Create(temporaryApkPath))
                    await file.CopyToAsync(stream, cancellationToken);

                bool installed = await Task.Run(() => AdbService.InstallApk(temporaryApkPath, deviceId), cancellationToken);
                if (!installed)
                    return StatusCode(500, new { success = false, message = "ADB không thể cài đặt file APK." });

                return Ok(new
                {
                    success = true,
                    data = new { deviceId, fileName = Path.GetFileName(file.FileName) }
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(499, new { success = false, message = "Đã hủy cài đặt APK." });
            }
            catch (Exception error)
            {
                return StatusCode(500, new { success = false, message = error.Message });
            }
            finally
            {
                try { System.IO.File.Delete(temporaryApkPath); } catch { }
            }
        }

        [HttpGet]
        public IActionResult GetDevices()
        {
            try
            {
                var devices = _deviceManager.GetDevices();

                return Ok(new
                {
                    success = true,
                    data = devices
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

        [HttpGet("{deviceId}")]
        public IActionResult GetDevice(string deviceId)
        {
            try
            {
                var device = _deviceManager.GetDevice(deviceId);

                if (device == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy thiết bị",
                        deviceId
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = device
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

        [HttpDelete("offline")]
        public IActionResult DeleteAllOfflineDevices()
        {
            int deletedCount = _deviceManager.DeleteAllOfflineDevices();
            return Ok(new { success = true, data = new { deletedCount } });
        }

        [HttpDelete("{deviceId}")]
        public IActionResult DeleteOfflineDevice(string deviceId)
        {
            try
            {
                bool deleted = _deviceManager.DeleteOfflineDevice(deviceId);
                if (!deleted)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy thiết bị", deviceId });
                }

                return Ok(new { success = true, data = new { deviceId } });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { success = false, message = ex.Message, deviceId });
            }
        }

        [HttpPost("{deviceId}/random")]
        public async Task<IActionResult> RandomDeviceInfo(
            string deviceId,
            [FromBody] RandomDeviceRequest request
        )
        {
            try
            {
                var randomInfo = await _deviceManager.RandomDeviceInfoAsync(deviceId, request);

                if (randomInfo == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Random info thất bại. Không tìm thấy dữ liệu random hoặc device."
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = randomInfo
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

        [HttpPost("{deviceId}/change")]
        public IActionResult ChangeDeviceInfo(
            string deviceId,
            [FromBody] ChangeDeviceRequest request
        )
        {
            try
            {
                var config = _deviceManager.GetDeviceConfig(deviceId);
                config.SetMediaVolumeAfterChange = request.Options.SetMediaVolumeAfterChange;
                _deviceManager.SaveDeviceConfig(config);

                _ = _deviceManager.StartChangeDeviceInfoAsync(
                    deviceId,
                    request.TempInfo,
                    request.ResetFactory
                );

                return Ok(new
                {
                    success = true,
                    message = "Đã bắt đầu change device",
                    deviceId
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

        [HttpGet("{deviceId}/config")]
        public IActionResult GetDeviceConfig(string deviceId)
        {
            DeviceConfigModel config = _deviceManager.GetDeviceConfig(deviceId);

            return Ok(new
            {
                data = config
            });
        }

        [HttpPut("{deviceId}/config")]
        public IActionResult SaveDeviceConfig(string deviceId, [FromBody] DeviceConfigModel request)
        {
            request.Serial = deviceId;

            _deviceManager.SaveDeviceConfig(request);

            return Ok(new
            {
                data = request
            });
        }

    }
}
