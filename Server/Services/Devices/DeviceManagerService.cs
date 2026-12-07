using H2.Server.Android.Enums;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Requests.Devices;
using H2.Server.Android.Services.Devices;

using CoreDeviceChangeService =
    H2.Server.Android.Services.Devices.DeviceChangeService;

using CoreDeviceRandomService =
    H2.Server.Android.Services.Devices.DeviceRandomService;

namespace H2.Server.Services.Devices
{
    public class DeviceManagerService
    {
        private readonly DeviceListService _deviceListService;
        private readonly DeviceConfigService _deviceConfigService;
        private readonly CoreDeviceRandomService _coreDeviceRandomService;
        private readonly CoreDeviceChangeService _coreDeviceChangeService;
        private readonly DeviceRealtimeService _realtimeService;

        public DeviceManagerService(
            DeviceListService deviceListService,
            DeviceConfigService deviceConfigService,
            CoreDeviceRandomService coreDeviceRandomService,
            CoreDeviceChangeService coreDeviceChangeService,
            DeviceRealtimeService realtimeService
        )
        {
            _deviceListService = deviceListService;
            _deviceConfigService = deviceConfigService;
            _coreDeviceRandomService = coreDeviceRandomService;
            _coreDeviceChangeService = coreDeviceChangeService;
            _realtimeService = realtimeService;
        }

        public List<DeviceModel> GetDevices()
        {
            return _deviceListService.GetDevices();
        }

        public DeviceModel? GetDevice(string deviceId)
        {
            return _deviceListService.GetDevice(deviceId);
        }

        public bool DeleteOfflineDevice(string deviceId)
        {
            return _deviceListService.DeleteOfflineDevice(deviceId);
        }

        public int DeleteAllOfflineDevices()
        {
            return _deviceListService.DeleteAllOfflineDevices();
        }

        public DeviceConfigModel GetDeviceConfig(string deviceId)
        {
            return _deviceConfigService.LoadConfigForDevice(deviceId);
        }

        public void SaveDeviceConfig(DeviceConfigModel config)
        {
            _deviceConfigService.SaveConfigForDevice(config);
        }

        public async Task<DeviceModel?> RandomDeviceInfoAsync(
            string deviceId,
            RandomDeviceRequest request
        )
        {
            DeviceModel? currentDevice =
                _deviceListService.GetOrRefreshDevice(deviceId);

            if (currentDevice == null)
            {
                return null;
            }

            return await _coreDeviceRandomService
                .RandomDeviceInfoAsync(
                    currentDevice,
                    request,
                    async (status, message) =>
                    {
                        _realtimeService.SendDeviceActionStatusChangedAsync(
                            currentDevice,
                            status,
                            message
                        );

                        await Task.CompletedTask;
                    }
                );
        }

        public Task StartChangeDeviceInfoAsync(
            string deviceId,
            DeviceModel tempInfo,
            bool resetFactory
        )
        {
            return ChangeDeviceInfoAsync(deviceId, tempInfo, resetFactory, throwOnError: false);
        }

        public Task ChangeDeviceInfoForWorkflowAsync(
            string deviceId,
            DeviceModel tempInfo,
            bool resetFactory
        )
        {
            return ChangeDeviceInfoAsync(deviceId, tempInfo, resetFactory, throwOnError: true);
        }

        private Task ChangeDeviceInfoAsync(
            string deviceId,
            DeviceModel tempInfo,
            bool resetFactory,
            bool throwOnError
        )
        {
            return Task.Run(async () =>
            {
                DeviceModel? device =
                    _deviceListService.GetOrRefreshDevice(deviceId);

                if (device == null)
                {
                    throw new Exception(
                        "Không tìm thấy thiết bị"
                    );
                }

                DeviceConfigModel config =
                    _deviceConfigService
                        .LoadConfigForDevice(deviceId);

                try
                {
                    await _coreDeviceChangeService.ChangeAsync(
                        device,
                        tempInfo,
                        config,
                        resetFactory,
                        async (status, message) =>
                        {
                            _realtimeService.SendDeviceActionStatusChangedAsync(
                                device,
                                status,
                                message
                            );

                            await Task.CompletedTask;
                        }
                    );

                    _deviceListService
                        .UpdateDeviceInfoAfterChange(
                            device,
                            tempInfo
                        );

                    await _realtimeService.SendDeviceModelChangedAsync(
                        device.DeviceId,
                        device.Model
                    );
                }
                catch (Exception ex)
                {
                    DeviceActionStatus status =
                        ex.Message == "TimeOut"
                            ? DeviceActionStatus.RebootFailed
                            : DeviceActionStatus.SaveInfoFail;

                    string message =
                        ex.Message == "TimeOut"
                            ? "Quá thời gian khởi động"
                            : ex.Message;

                    _realtimeService.SendDeviceActionStatusChangedAsync(
                        device,
                        status,
                        message
                    );

                    if (throwOnError) throw;
                }
            });
        }
    }
}
