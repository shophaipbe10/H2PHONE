using Microsoft.AspNetCore.SignalR;
using H2.Server.Android.Enums;
using H2.Server.Android.Models.Devices;
using H2.Server.Hubs;

namespace H2.Server.Services.Devices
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

        public Task SendDeviceModelChangedAsync(
            string deviceId,
            string? model,
            CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients.All.SendAsync(
                "OnChangeModel",
                new
                {
                    deviceId,
                    model,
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
