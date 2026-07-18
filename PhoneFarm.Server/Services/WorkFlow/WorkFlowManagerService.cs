using PhoneFarm.Core.Models.WorkFlow;
using PhoneFarm.Core.Requests.WorkFlow;
using PhoneFarm.Server.Services.Devices;

using CoreWorkflowService =
    PhoneFarm.Core.Services.WorkFlow.WorkflowService;

namespace PhoneFarm.Server.Services.WorkFlow
{
    public class WorkFlowManagerService
    {
        private readonly ILogger<WorkFlowManagerService> _logger;
        private readonly CoreWorkflowService _workflowService;
        private readonly DeviceManagerService _deviceManagerService;
        private readonly DeviceRealtimeService _deviceRealtimeService;

        public WorkFlowManagerService(
            ILogger<WorkFlowManagerService> logger,
            CoreWorkflowService workflowService,
            DeviceManagerService deviceManagerService,
            DeviceRealtimeService deviceRealtimeService
        )
        {
            _logger = logger;
            _workflowService = workflowService;
            _deviceManagerService = deviceManagerService;
            _deviceRealtimeService = deviceRealtimeService;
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

        public Task<object> RunAsync(
            RunWorkflowRequest request
        )
        {
            return _workflowService.RunAsync(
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
    }
}