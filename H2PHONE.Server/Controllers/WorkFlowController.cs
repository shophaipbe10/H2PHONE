using Microsoft.AspNetCore.Mvc;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Server.Services.WorkFlow;

namespace H2PHONE.Server.Controllers
{
    [ApiController]
    [Route("api/workflows")]
    public class WorkFlowController : ControllerBase
    {
        private readonly WorkFlowManagerService
            _workFlowManagerService;

        public WorkFlowController(
            WorkFlowManagerService workFlowManagerService
        )
        {
            _workFlowManagerService =
                workFlowManagerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var workflows =
                await _workFlowManagerService
                    .GetAllAsync();

            return Ok(workflows);
        }

        [HttpGet("logs")]
        public IActionResult GetLogs()
        {
            return Ok(_workFlowManagerService.GetLogs());
        }

        [HttpGet("running")]
        public IActionResult GetRunning()
        {
            return Ok(_workFlowManagerService.GetRunningDeviceIds());
        }

        [HttpGet("running/details")]
        public IActionResult GetRunningDetails()
        {
            return Ok(_workFlowManagerService.GetRunningWorkflows());
        }

        [HttpGet("stop-after-cycle/pending")]
        public IActionResult GetPendingStopAfterCurrentCycle()
        {
            return Ok(_workFlowManagerService.GetStopAfterCurrentCycleDeviceIds());
        }

        [HttpDelete("logs")]
        public IActionResult ClearLogs()
        {
            _workFlowManagerService.ClearLogs();
            return Ok(new { message = "Đã xoá log workflow" });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(
            string id
        )
        {
            var workflow =
                await _workFlowManagerService
                    .GetByIdAsync(id);

            if (workflow == null)
            {
                return NotFound(
                    new
                    {
                        message =
                            "Không tìm thấy workflow"
                    }
                );
            }

            return Ok(workflow);
        }

        [HttpPost]
        public async Task<IActionResult> Save(
            [FromBody] SaveWorkflowRequest request
        )
        {
            try
            {
                var workflow =
                    await _workFlowManagerService
                        .SaveAsync(request);

                return Ok(
                    new
                    {
                        message =
                            "Lưu workflow thành công",

                        data = workflow
                    }
                );
            }
            catch (ArgumentException exception)
            {
                return BadRequest(
                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
            catch (Exception exception)
            {
                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,

                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            string id,
            [FromBody] SaveWorkflowRequest request
        )
        {
            try
            {
                request.Id = id;

                var workflow =
                    await _workFlowManagerService
                        .SaveAsync(request);

                return Ok(
                    new
                    {
                        message =
                            "Cập nhật workflow thành công",

                        data = workflow
                    }
                );
            }
            catch (ArgumentException exception)
            {
                return BadRequest(
                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
            catch (Exception exception)
            {
                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,

                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(
            string id
        )
        {
            bool deleted =
                await _workFlowManagerService
                    .DeleteAsync(id);

            if (!deleted)
            {
                return NotFound(
                    new
                    {
                        message =
                            "Không tìm thấy workflow"
                    }
                );
            }

            return Ok(
                new
                {
                    message =
                        "Xoá workflow thành công"
                }
            );
        }

        [HttpPost("run")]
        public async Task<IActionResult> Run(
            [FromBody] RunWorkflowRequest request
        )
        {
            try
            {
                object result =
                    await _workFlowManagerService
                        .RunAsync(request);

                return Ok(result);
            }
            catch (KeyNotFoundException exception)
            {
                return NotFound(
                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
            catch (ArgumentException exception)
            {
                return BadRequest(
                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
            catch (Exception exception)
            {
                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,

                    new
                    {
                        message =
                            exception.Message
                    }
                );
            }
        }

        [HttpPost("stop/{deviceId}")]
        public IActionResult Stop(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return BadRequest(new { message = "Thiếu deviceId" });

            bool stopped = _workFlowManagerService.Stop(deviceId.Trim());
            return Ok(new
            {
                success = stopped,
                message = stopped ? "Đã gửi lệnh dừng workflow" : "Device không có workflow đang chạy"
            });
        }

        [HttpPost("stop-after-cycle/{deviceId}")]
        public IActionResult StopAfterCurrentCycle(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return BadRequest(new { message = "Thiếu deviceId" });

            bool requested = _workFlowManagerService.StopAfterCurrentCycle(deviceId.Trim());
            return Ok(new
            {
                success = requested,
                message = requested
                    ? "Đã yêu cầu dừng sau khi hoàn tất lượt hiện tại"
                    : "Device không có workflow đang chạy"
            });
        }

        [HttpPost("continue-after-cycle/{deviceId}")]
        public IActionResult CancelStopAfterCurrentCycle(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return BadRequest(new { message = "Thiếu deviceId" });

            bool cancelled = _workFlowManagerService.CancelStopAfterCurrentCycle(deviceId.Trim());
            return Ok(new
            {
                success = cancelled,
                message = cancelled
                    ? "Đã hủy yêu cầu dừng, workflow sẽ tiếp tục chạy"
                    : "Không có yêu cầu dừng đang chờ"
            });
        }
    }
}
