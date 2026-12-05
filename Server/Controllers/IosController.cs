using H2.Server.Requests.Ios;
using H2.Server.Services.Ios;
using Microsoft.AspNetCore.Mvc;

namespace H2.Server.Controllers;

[ApiController]
[Route("api/ios")]
public sealed class IosController(IosControlService service) : ControllerBase
{
    [HttpGet("usb")]
    public async Task<IActionResult> Usb(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => await service.ListUsbDevicesAsync(cancellationToken));

    [HttpGet("connections")]
    public IActionResult Connections() => Ok(new { success = true, data = service.ListConnections() });

    [HttpPost("connections")]
    public async Task<IActionResult> Connect([FromBody] ConnectIosRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => service.ConnectAsync(request.Transport, request.Udid, request.Address, request.Port, cancellationToken));

    [HttpPost("scan-wifi")]
    public async Task<IActionResult> ScanWifi(CancellationToken cancellationToken) =>
        await ExecuteAsync(() => service.ScanWifiAsync(cancellationToken));

    [HttpDelete("connections/{id}")]
    public IActionResult Disconnect(string id) => service.Disconnect(id)
        ? Ok(new { success = true, data = new { id } })
        : NotFound(new { success = false, message = "Không tìm thấy kết nối iOS." });

    [HttpPost("connections/{id}/rpc")]
    public async Task<IActionResult> Call(string id, [FromBody] CallIosRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(() => service.CallAsync(id, request.Method, request.Params, cancellationToken));

    private async Task<IActionResult> ExecuteAsync<T>(Func<Task<T>> action)
    {
        try { return Ok(new { success = true, data = await action() }); }
        catch (ArgumentException error) { return BadRequest(new { success = false, message = error.Message }); }
        catch (KeyNotFoundException error) { return NotFound(new { success = false, message = error.Message }); }
        catch (Exception error) { return StatusCode(500, new { success = false, message = error.Message }); }
    }
}
