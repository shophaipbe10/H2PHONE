using H2.Server.Android.Services.Box;
using Microsoft.AspNetCore.Mvc;

namespace H2.Server.Controllers;

[ApiController]
[Route("api/box")]
public sealed class BoxController(BoxControlService box) : ControllerBase
{
    [HttpGet("ports")]
    public IActionResult Ports() => Ok(new { success = true, data = box.GetPorts() });

    [HttpGet]
    public IActionResult Status() => Execute(box.GetStatus);

    [HttpGet("logs")]
    public IActionResult Logs() => Ok(new { success = true, data = box.GetLogs() });

    [HttpDelete("logs")]
    public IActionResult ClearLogs()
    {
        box.ClearLogs();
        return Ok(new { success = true });
    }

    [HttpPost("connect")]
    public IActionResult Connect([FromBody] ConnectBoxRequest request) => Execute(() => box.Connect(request.PortName));

    [HttpPost("disconnect")]
    public IActionResult Disconnect() => Execute(box.Disconnect);

    [HttpPost("refresh")]
    public IActionResult Refresh() => Execute(box.Refresh);

    [HttpPost("scan-adb-order")]
    public IActionResult ScanAdbOrder() => Execute(box.ScanAdbOrder);

    [HttpGet("scan-adb-order/progress")]
    public IActionResult ScanAdbOrderProgress() => Ok(new { success = true, data = box.GetScanProgress() });

    [HttpPost("mode")]
    public IActionResult SetMode([FromBody] BoxModeRequest request) => Execute(() => box.SetMode(request.Channel, request.Mode));

    [HttpPost("reboot")]
    public IActionResult Reboot([FromBody] BoxRebootRequest request) => Execute(() => box.Reboot(request.Channel));

    [HttpPost("fan-speed")]
    public IActionResult SetFanSpeed([FromBody] BoxFanSpeedRequest request) => Execute(() => box.SetFanSpeed(request.Speed));

    [HttpPost("default-mode")]
    public IActionResult SetDefaultMode([FromBody] BoxDefaultModeRequest request) => Execute(() => box.SetDefaultMode(request.Mode));

    private IActionResult Execute(Func<BoxStatus> action)
    {
        try { return Ok(new { success = true, data = action() }); }
        catch (ArgumentException error) { return BadRequest(new { success = false, message = error.Message }); }
        catch (Exception error) when (error is InvalidOperationException or TimeoutException or PlatformNotSupportedException or System.ComponentModel.Win32Exception or IOException)
        {
            return StatusCode(503, new { success = false, message = error.Message });
        }
    }
}

public sealed record ConnectBoxRequest(string PortName);
public sealed record BoxModeRequest(int? Channel, int Mode);
public sealed record BoxRebootRequest(int? Channel);
public sealed record BoxFanSpeedRequest(int Speed);
public sealed record BoxDefaultModeRequest(int Mode);
