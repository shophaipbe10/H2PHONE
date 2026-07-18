using PhoneFarm.Core.Enums;
using PhoneFarm.Core.Models.Devices;
using PhoneFarm.Core.Requests.Devices;
using PhoneFarm.Core.Services.Devices;

using CoreDeviceChangeService =
    PhoneFarm.Core.Services.Devices.DeviceChangeService;

using CoreDeviceRandomService =
    PhoneFarm.Core.Services.Devices.DeviceRandomService;

namespace PhoneFarm.Server.Services.Devices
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
                }
            });
        }
    }
}