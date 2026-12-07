using Microsoft.AspNetCore.Mvc;
using H2.Server.Android.Requests.Workflow;
using H2.Server.Services.Workflow;
using H2.Server.Android.Services.Workflow;

namespace H2.Server.Controllers
{
    [ApiController]
    [Route("api/workflows")]
    public class WorkflowController : ControllerBase
    {
        private readonly WorkflowManagerService
            _workFlowManagerService;
        private readonly WorkflowSqliteService _workflowSqliteService;

        public WorkflowController(
            WorkflowManagerService workFlowManagerService,
            WorkflowSqliteService workflowSqliteService
        )
        {
            _workFlowManagerService =
                workFlowManagerService;
            _workflowSqliteService = workflowSqliteService;
        }

        [HttpGet("folders")]
        public async Task<IActionResult> GetFolders() =>
            Ok(await _workflowSqliteService.GetFoldersAsync());

        [HttpPost("folders")]
        public async Task<IActionResult> CreateFolder([FromBody] WorkflowFolderNameRequest request)
        {
            try { return Ok(await _workflowSqliteService.CreateFolderAsync(request.Name)); }
            catch (ArgumentException error) { return BadRequest(new { message = error.Message }); }
        }

        [HttpPut("folders/order")]
        public async Task<IActionResult> ReorderFolders([FromBody] ReorderWorkflowFoldersRequest request)
        {
            try
            {
                await _workflowSqliteService.ReorderFoldersAsync(request.FolderIds);
                return Ok(new { message = "Đã sắp xếp thư mục" });
            }
            catch (ArgumentException error) { return BadRequest(new { message = error.Message }); }
        }

        [HttpPut("order")]
        public async Task<IActionResult> ReorderWorkflows([FromBody] ReorderWorkflowsRequest request)
        {
            try
            {
                await _workflowSqliteService.ReorderWorkflowsAsync(request.FolderId, request.WorkflowIds);
                return Ok(new { message = "Đã sắp xếp luồng" });
            }
            catch (ArgumentException error) { return BadRequest(new { message = error.Message }); }
        }

        [HttpPut("folders/{id}")]
        public async Task<IActionResult> RenameFolder(string id, [FromBody] WorkflowFolderNameRequest request)
        {
            try
            {
                return await _workflowSqliteService.RenameFolderAsync(id, request.Name)
                    ? Ok(new { message = "Đã đổi tên thư mục" })
                    : NotFound(new { message = "Không tìm thấy thư mục" });
            }
            catch (ArgumentException error) { return BadRequest(new { message = error.Message }); }
        }

        [HttpDelete("folders/{id}")]
        public async Task<IActionResult> DeleteFolder(string id)
        {
            try
            {
                return await _workflowSqliteService.DeleteFolderAsync(id)
                    ? Ok(new { message = "Đã xóa thư mục" })
                    : NotFound(new { message = "Không tìm thấy thư mục" });
            }
            catch (ArgumentException error) { return BadRequest(new { message = error.Message }); }
        }

        [HttpPut("{id}/folder")]
        public async Task<IActionResult> MoveWorkflow(string id, [FromBody] MoveWorkflowFolderRequest request)
        {
            try
            {
                return await _workflowSqliteService.MoveWorkflowAsync(id, request.FolderId)
                    ? Ok(new { message = "Đã chuyển luồng" })
                    : NotFound(new { message = "Không tìm thấy luồng" });
            }
            catch (ArgumentException error) { return BadRequest(new { message = error.Message }); }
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
