using H2.Server.Android.Enums;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Services.Adb;

namespace H2.Server.Services.Devices
{
    public class DeviceStatusMonitorService : BackgroundService
    {
        private readonly DeviceRealtimeService _realtimeService;
        private readonly ILogger<DeviceStatusMonitorService> _logger;
        private readonly AdbRestartCoordinator _adbRestartCoordinator;
        private readonly UnauthorizedAdbRecoveryPolicy _unauthorizedRecoveryPolicy;

        private readonly Dictionary<string, DeviceStatus>
        _lastStatusByDeviceId = new();

        public DeviceStatusMonitorService(
            DeviceRealtimeService realtimeService,
            ILogger<DeviceStatusMonitorService> logger,
            AdbRestartCoordinator adbRestartCoordinator,
            UnauthorizedAdbRecoveryPolicy unauthorizedRecoveryPolicy)
        {
            _realtimeService = realtimeService;
            _logger = logger;
            _adbRestartCoordinator = adbRestartCoordinator;
            _unauthorizedRecoveryPolicy = unauthorizedRecoveryPolicy;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    List<DeviceModel> currentDevices = AdbService.GetCurrentDevices();
                    if (AdbService.TryHasUnauthorizedDevice(out bool hasUnauthorized) &&
                        _unauthorizedRecoveryPolicy.Observe(hasUnauthorized))
                    {
                        _logger.LogWarning(
                            "Unauthorized ADB device detected; waiting for workflow cycle boundaries before restarting ADB"
                        );
                        _ = ObserveRestartAsync(
                            _adbRestartCoordinator.RequestRestartAsync(stoppingToken)
                        );
                    }

                    HashSet<string> currentDeviceIds = currentDevices
                        .Where(x => !string.IsNullOrWhiteSpace(x.DeviceId))
                        .Select(x => x.DeviceId)
                        .ToHashSet();

                    foreach (DeviceModel device in currentDevices)
                    {
                        string deviceId = device.DeviceId;

                        if (string.IsNullOrWhiteSpace(deviceId))
                        {
                            continue;
                        }

                        DeviceStatus currentStatus = device.Status;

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

        private async Task ObserveRestartAsync(Task restartTask)
        {
            try
            {
                await restartTask;
                _logger.LogInformation("Coordinated ADB server restart completed");
            }
            catch (OperationCanceledException)
            {
                // App stopping.
            }
            catch (Exception error)
            {
                _logger.LogError(error, "Coordinated ADB server restart failed");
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
