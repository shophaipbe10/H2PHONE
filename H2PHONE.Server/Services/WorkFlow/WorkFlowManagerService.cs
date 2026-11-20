using H2PHONE.Core.Models.WorkFlow;
using System.Collections.Concurrent;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.WorkFlow;
using H2PHONE.Server.Services.Devices;
using H2PHONE.Server.Models;

using CoreWorkflowService =
    H2PHONE.Core.Services.WorkFlow.WorkflowService;

namespace H2PHONE.Server.Services.WorkFlow
{
    public class WorkFlowManagerService
    {
        private readonly ILogger<WorkFlowManagerService> _logger;
        private readonly CoreWorkflowService _workflowService;
        private readonly DeviceManagerService _deviceManagerService;
        private readonly DeviceRealtimeService _deviceRealtimeService;
        private readonly WorkflowCancellationService _workflowCancellationService;
        private readonly WorkflowLogService _workflowLogService;
        private readonly NamedCycleRunNowService _namedCycleRunNow;

        public WorkFlowManagerService(
            ILogger<WorkFlowManagerService> logger,
            CoreWorkflowService workflowService,
            DeviceManagerService deviceManagerService,
            DeviceRealtimeService deviceRealtimeService,
            WorkflowCancellationService workflowCancellationService,
            WorkflowLogService workflowLogService,
            NamedCycleRunNowService namedCycleRunNow
        )
        {
            _logger = logger;
            _workflowService = workflowService;
            _deviceManagerService = deviceManagerService;
            _deviceRealtimeService = deviceRealtimeService;
            _workflowCancellationService = workflowCancellationService;
            _workflowLogService = workflowLogService;
            _namedCycleRunNow = namedCycleRunNow;
        }

        public Task<List<WorkflowFileItem>> GetAllAsync()
        {
            return _workflowService.GetAllAsync();
        }

        public Task<WorkflowFileItem?> GetByIdAsync(string id)
        {
            return _workflowService.GetByIdAsync(id);
        }

        public Task<WorkflowFileItem> SaveAsync(
            SaveWorkflowRequest request
        )
        {
            return _workflowService.SaveAsync(request);
        }

        public Task<bool> DeleteAsync(string id)
        {
            return _workflowService.DeleteAsync(id);
        }

        public async Task<object> RunAsync(
            RunWorkflowRequest request
        )
        {
            string runId = Guid.NewGuid().ToString("N");
            string? workflowName = null;

            if (!string.IsNullOrWhiteSpace(request.WorkflowId))
            {
                WorkflowFileItem? workflow = await _workflowService.GetByIdAsync(request.WorkflowId.Trim());
                workflowName = workflow?.Name;
            }

            List<string> deviceIds = request.DeviceIds?
                .Where(deviceId => !string.IsNullOrWhiteSpace(deviceId))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new();

            _namedCycleRunNow.RegisterStartedDevices(deviceIds);

            Dictionary<string, CancellationTokenSource> cancellationSources = deviceIds.ToDictionary(
                deviceId => deviceId,
                deviceId => _workflowCancellationService.Start(
                    deviceId,
                    request.WorkflowId,
                    workflowName,
                    request.LoginDate
                ),
                StringComparer.OrdinalIgnoreCase
            );

            ConcurrentDictionary<string, byte> completedDevices = new(StringComparer.OrdinalIgnoreCase);

            void CompleteDevice(string deviceId)
            {
                if (!cancellationSources.TryGetValue(deviceId, out CancellationTokenSource? source) ||
                    !completedDevices.TryAdd(deviceId, 0))
                    return;

                _namedCycleRunNow.Complete(deviceId);
                _workflowCancellationService.Complete(deviceId, source);
            }

            try
            {
                return await _workflowService.RunAsync(
                request: request,

                randomDeviceInfoAsync:
                    _deviceManagerService.RandomDeviceInfoAsync,

                changeDeviceInfoAsync:
                    _deviceManagerService.ChangeDeviceInfoForWorkflowAsync,

                onError: (exception, message) =>
                {
                    _logger.LogError(
                        exception,
                        "{Message}",
                        message
                    );
                },

                onWarning: message =>
                {
                    _logger.LogWarning(
                        "{Message}",
                        message
                    );
                },

                onStatusChanged: (
                    deviceId,
                    descriptionStatus,
                    errorMessage
                ) =>
                {
                    H2PHONE.Core.Requests.WorkFlow.WorkflowNodeRequest? node = request.Nodes?
                        .Where(item => !string.IsNullOrWhiteSpace(item.ActionText))
                        .OrderByDescending(item => item.ActionText.Length)
                        .FirstOrDefault(item => descriptionStatus.StartsWith(
                            item.ActionText.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        ));

                    string status = ResolveLogStatus(descriptionStatus, errorMessage);
                    string deviceDescriptionStatus =
                        status == "success" &&
                        string.Equals(node?.Type, "end", StringComparison.OrdinalIgnoreCase)
                            ? GetFirstLine(descriptionStatus)
                            : descriptionStatus;
                    Task deviceStatusTask = _deviceRealtimeService.SendDeviceStatusChangedAsync(
                            deviceId,
                            deviceDescriptionStatus,
                            errorMessage
                        );

                    Task workflowLogTask = _workflowLogService.AddAsync(new WorkflowLogItem
                    {
                        RunId = runId,
                        WorkflowId = request.WorkflowId,
                        WorkflowName = workflowName,
                        DeviceId = deviceId,
                        NodeId = node?.Id,
                        NodeType = node?.Type,
                        ActionText = node?.ActionText?.Trim() ?? descriptionStatus,
                        Status = status,
                        Message = descriptionStatus,
                        ErrorMessage = errorMessage
                    }, persistCycleError: request.Nodes?.Any(item =>
                        string.Equals(item.Type, "workflow_cycle", StringComparison.OrdinalIgnoreCase)) == true);

                    return Task.WhenAll(deviceStatusTask, workflowLogTask);
                },
                onDeviceFinished: CompleteDevice
                );
            }
            finally
            {
                foreach (string deviceId in deviceIds)
                    CompleteDevice(deviceId);
            }
        }

        public bool Stop(string deviceId)
        {
            return _workflowCancellationService.Stop(deviceId);
        }

        public bool StopAfterCurrentCycle(string deviceId)
        {
            return _workflowCancellationService.StopAfterCurrentCycle(deviceId);
        }

        public bool CancelStopAfterCurrentCycle(string deviceId)
        {
            return _workflowCancellationService.CancelStopAfterCurrentCycle(deviceId);
        }

        public IReadOnlyList<string> GetRunningDeviceIds()
        {
            return _workflowCancellationService.GetRunningDeviceIds();
        }

        public IReadOnlyList<WorkflowCancellationService.RunningWorkflowInfo> GetRunningWorkflows()
        {
            return _workflowCancellationService.GetRunningWorkflows();
        }

        public IReadOnlyList<string> GetStopAfterCurrentCycleDeviceIds()
        {
            return _workflowCancellationService.GetStopAfterCurrentCycleDeviceIds();
        }

        public IReadOnlyList<WorkflowLogItem> GetLogs()
        {
            return _workflowLogService.GetRecent();
        }

        public void ClearLogs()
        {
            _workflowLogService.Clear();
        }

        private static string ResolveLogStatus(string message, string? errorMessage)
        {
            if (!string.IsNullOrWhiteSpace(errorMessage) ||
                message.Contains("thất bại", StringComparison.OrdinalIgnoreCase))
                return "failed";

            if (message.Contains("thành công", StringComparison.OrdinalIgnoreCase))
                return "success";

            if (message.Contains("Đã dừng", StringComparison.OrdinalIgnoreCase))
                return "stopped";

            return "running";
        }

        private static string GetFirstLine(string message)
        {
            int lineBreakIndex = message.IndexOfAny(new[] { '\r', '\n' });
            return lineBreakIndex >= 0
                ? message[..lineBreakIndex]
                : message;
        }
    }
}
