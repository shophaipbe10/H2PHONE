using Microsoft.AspNetCore.SignalR;
using PhoneFarm.Core.Enums;
using PhoneFarm.Core.Models.Devices;
using PhoneFarm.Server.Hubs;

namespace PhoneFarm.Server.Services.Devices
{
    public class DeviceRealtimeService
    {
        private readonly IHubContext<DeviceHub> _hubContext;

        public DeviceRealtimeService(IHubContext<DeviceHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public void SendDeviceActionStatusChangedAsync(DeviceModel device, DeviceActionStatus status, string? errorMessage = null)
        {
            device.ActionStatus = status;

            string descriptionStatus =
                status.GetEnumDescription();

            string logMessage = string.IsNullOrWhiteSpace(errorMessage)
                    ? $"[{device.DeviceId}] {descriptionStatus}"
                    : $"[{device.DeviceId}] " +
                      $"{descriptionStatus} - " +
                      $"Lỗi: {errorMessage}";

            Console.WriteLine(logMessage);

            _ = _hubContext.Clients.All.SendAsync("OnDeviceStatusChanged", new
            {
                deviceId = device.DeviceId,
                descriptionStatus,
                errorMessage,
                updatedAt = DateTime.Now
            });
        }

        public Task SendDeviceStatusChangedAsync(
            string deviceId,
            string descriptionStatus,
            string? errorMessage = null,
            CancellationToken cancellationToken = default
        )
        {
            string logMessage = string.IsNullOrWhiteSpace(errorMessage)
                ? $"[{deviceId}] {descriptionStatus}"
                : $"[{deviceId}] {descriptionStatus} - Lỗi: {errorMessage}";

            Console.WriteLine(logMessage);

            return _hubContext.Clients.All.SendAsync(
                "OnDeviceStatusChanged",
                new
                {
                    deviceId,
                    descriptionStatus,
                    errorMessage,
                    updatedAt = DateTime.Now
                },
                cancellationToken
            );
        }
        public Task SendDeviceConnectionChangedAsync(
             string deviceId,
             string deviceStatus,
             CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients.All.SendAsync(
                "OnDeviceConnectionChanged",
                new
                {
                    deviceId,
                    deviceStatus,
                    updatedAt = DateTime.Now
                },
                cancellationToken
            );
        }
    }
}