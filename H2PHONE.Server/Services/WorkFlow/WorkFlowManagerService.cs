using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.WorkFlow;
using H2PHONE.Server.Services.Devices;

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

        public WorkFlowManagerService(
            ILogger<WorkFlowManagerService> logger,
            CoreWorkflowService workflowService,
            DeviceManagerService deviceManagerService,
            DeviceRealtimeService deviceRealtimeService,
            WorkflowCancellationService workflowCancellationService
        )
        {
            _logger = logger;
            _workflowService = workflowService;
            _deviceManagerService = deviceManagerService;
            _deviceRealtimeService = deviceRealtimeService;
            _workflowCancellationService = workflowCancellationService;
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
            List<string> deviceIds = request.DeviceIds?
                .Where(deviceId => !string.IsNullOrWhiteSpace(deviceId))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new();

            Dictionary<string, CancellationTokenSource> cancellationSources = deviceIds.ToDictionary(
                deviceId => deviceId,
                deviceId => _workflowCancellationService.Start(deviceId),
                StringComparer.OrdinalIgnoreCase
            );

            try
            {
                return await _workflowService.RunAsync(
                request: request,

                randomDeviceInfoAsync:
                    _deviceManagerService.RandomDeviceInfoAsync,

                changeDeviceInfoAsync:
                    _deviceManagerService.StartChangeDeviceInfoAsync,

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
                    return _deviceRealtimeService.SendDeviceStatusChangedAsync(
                            deviceId,
                            descriptionStatus,
                            errorMessage
                        );
                }
                );
            }
            finally
            {
                foreach ((string deviceId, CancellationTokenSource source) in cancellationSources)
                    _workflowCancellationService.Complete(deviceId, source);
            }
        }

        public bool Stop(string deviceId)
        {
            return _workflowCancellationService.Stop(deviceId);
        }
    }
}
