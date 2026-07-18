using Microsoft.AspNetCore.Mvc;
using PhoneFarm.Core.Models.Devices;
using PhoneFarm.Core.Requests.Devices;
using PhoneFarm.Server.Requests.Devices;
using PhoneFarm.Server.Services.Devices;

namespace PhoneFarm.Server.Controllers
{
    [ApiController]
    [Route("api/devices")]
    public class DevicesController : ControllerBase
    {
        private readonly DeviceManagerService _deviceManager;

        public DevicesController(DeviceManagerService deviceManager)
        {
            _deviceManager = deviceManager;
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