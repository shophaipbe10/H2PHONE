using H2PHONE.Core.Enums;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Services.Android;
using H2PHONE.Server.Services.Proxy;

namespace H2PHONE.Server.Services.Devices
{
    public class DeviceStatusMonitorService : BackgroundService
    {
        private readonly DeviceRealtimeService _realtimeService;
        private readonly ILogger<DeviceStatusMonitorService> _logger;
        private readonly ProxyBridgeRecoveryService _proxyBridgeRecovery;

        private readonly Dictionary<string, DeviceStatus>
        _lastStatusByDeviceId = new();

        public DeviceStatusMonitorService(DeviceRealtimeService realtimeService, ILogger<DeviceStatusMonitorService> logger,
            ProxyBridgeRecoveryService proxyBridgeRecovery)
        {
            _realtimeService = realtimeService;
            _logger = logger;
            _proxyBridgeRecovery = proxyBridgeRecovery;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    IReadOnlyList<(string DeviceId, string State)> currentDevices =
                        await ADBCommandService.ListDeviceStatesAsync(stoppingToken);

                    HashSet<string> currentDeviceIds = currentDevices
                        .Where(x => !string.IsNullOrWhiteSpace(x.DeviceId))
                        .Select(x => x.DeviceId)
                        .ToHashSet();

                    foreach (var device in currentDevices)
                    {
                        string deviceId = device.DeviceId;

                        if (string.IsNullOrWhiteSpace(deviceId))
                        {
                            continue;
                        }

                        DeviceStatus currentStatus = device.State == "recovery"
                            ? DeviceStatus.Recovery
                            : DeviceStatus.Online;

                        bool isChanged =
                            !_lastStatusByDeviceId.TryGetValue(
                                deviceId,
                                out DeviceStatus previousStatus
                            ) ||
                            previousStatus != currentStatus;

                        _lastStatusByDeviceId[deviceId] =
                            currentStatus;

                        if (!isChanged)
                        {
                            continue;
                        }

                        await SendConnectionChangedAsync(
                            deviceId,
                            currentStatus.ToString(),
                            stoppingToken
                        );
                        if (currentStatus == DeviceStatus.Online)
                            await _proxyBridgeRecovery.CheckDeviceAsync(deviceId, stoppingToken);
                    }

                    List<string> disconnectedDeviceIds = _lastStatusByDeviceId.Keys
                        .Where(deviceId => !currentDeviceIds.Contains(deviceId))
                        .ToList();

                    foreach (string disconnectedDeviceId in disconnectedDeviceIds)
                    {
                        _lastStatusByDeviceId.Remove(disconnectedDeviceId);

                        await SendConnectionChangedAsync(
                            disconnectedDeviceId,
                            "Offline",
                            stoppingToken
                        );
                    }
                }
                catch (TaskCanceledException)
                {
                    // App stopping.
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Check device status failed");
                }

                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }

        private async Task SendConnectionChangedAsync(
            string deviceId,
            string deviceStatus,
            CancellationToken stoppingToken)
        {
            await _realtimeService.SendDeviceConnectionChangedAsync(
                deviceId,
              deviceStatus,
                stoppingToken
            );

            _logger.LogInformation(
                "Device connection changed: {DeviceId} - {deviceStatus}",
                deviceId,
                deviceStatus
            );
        }
    }
}
