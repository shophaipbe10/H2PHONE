using H2.Server.Android.Models.Devices;
using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Services.Devices
{
    public class LocalDeviceService
    {
        private readonly string _deviceDirectory;

        public LocalDeviceService()
            : this(new AppStoragePathService())
        {
        }

        public LocalDeviceService(AppStoragePathService storagePathService)
        {
            _deviceDirectory = storagePathService.GetDirectoryPath("ConfigDevice");
        }

        public LocalDeviceService(string deviceDirectory)
        {
            _deviceDirectory = string.IsNullOrWhiteSpace(deviceDirectory)
                ? new AppStoragePathService().GetDirectoryPath("ConfigDevice")
                : deviceDirectory;
        }

        public string GetDevicePath() =>
            Path.Combine(_deviceDirectory, "device.json");

        public List<DeviceModel> GetAllDevice()
        {
            return JsonService<DeviceModel>.LoadConfiguration(GetDevicePath());
        }

        public void SaveAllDevice(List<DeviceModel> devices)
        {
            JsonService<DeviceModel>.SaveConfiguration(
                GetDevicePath(),
                devices ?? new List<DeviceModel>()
            );
        }

        public bool DeleteDevice(string deviceId)
        {
            List<DeviceModel> devices = GetAllDevice();
            int removedCount = devices.RemoveAll(device =>
                string.Equals(device.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase)
            );

            if (removedCount > 0)
            {
                SaveAllDevice(devices);
            }

            return removedCount > 0;
        }

        public int DeleteDevices(IEnumerable<string> deviceIds)
        {
            HashSet<string> targetDeviceIds = deviceIds
                .Where(deviceId => !string.IsNullOrWhiteSpace(deviceId))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (targetDeviceIds.Count == 0)
            {
                return 0;
            }

            List<DeviceModel> devices = GetAllDevice();
            int removedCount = devices.RemoveAll(device =>
                targetDeviceIds.Contains(device.DeviceId)
            );

            if (removedCount > 0)
            {
                SaveAllDevice(devices);
            }

            return removedCount;
        }
    }
}
