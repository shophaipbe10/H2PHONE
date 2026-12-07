using H2.Server.Android.Models.Devices;
using H2.Server.Android.Services.Adb;
using H2.Server.Android.Enums;

namespace H2.Server.Android.Services.Devices
{
    public class DeviceListService
    {
        private readonly DevicePropertyService _devicePropertyService;
        private readonly DeviceConfigService _deviceConfigService;
        private readonly LocalDeviceService _localDeviceService;

        private readonly object _lock = new();
        private List<DeviceModel> _devices = new();

        public DeviceListService(
            DevicePropertyService devicePropertyService,
            DeviceConfigService deviceConfigService,
            LocalDeviceService localDeviceService)
        {
            _devicePropertyService = devicePropertyService;
            _deviceConfigService = deviceConfigService;
            _localDeviceService = localDeviceService;
        }

        public List<DeviceModel> GetDevices()
        {
            lock (_lock)
            {
                LoadDevices();
                return _devices;
            }
        }

        public DeviceModel? GetDevice(string deviceId)
        {
            lock (_lock)
            {
                return _devices.FirstOrDefault(x =>
                    x.DeviceId == deviceId ||
                    x.SerialNo == deviceId
                );
            }
        }

        public DeviceModel? GetOrRefreshDevice(string deviceId)
        {
            lock (_lock)
            {
                DeviceModel? device = _devices.FirstOrDefault(x =>
                    x.DeviceId == deviceId ||
                    x.SerialNo == deviceId
                );

                if (device == null)
                {
                    List<DeviceModel> currentDevices = AdbService.GetCurrentDevices();

                    device = currentDevices.FirstOrDefault(x =>
                        x.DeviceId == deviceId ||
                        x.SerialNo == deviceId
                    );

                    if (device == null)
                    {
                        return null;
                    }

                    FillBaseDeviceInfo(device);
                    FillConfigInfo(device);

                    _devices.Add(device);
                }
                else
                {
                    DeviceModel? currentStatusDevice = AdbService
                        .GetCurrentDevices()
                        .FirstOrDefault(x => x.DeviceId == device.DeviceId);

                    if (currentStatusDevice != null)
                    {
                        device.Status = currentStatusDevice.Status;
                    }

                    FillBaseDeviceInfo(device);
                    FillConfigInfo(device);
                }

                _devicePropertyService.GetPropertyAndLicenseOfDevices(new List<DeviceModel> { device });

                FillConfigInfo(device);

                return device;
            }
        }

        public void LoadDevices()
        {
            List<DeviceModel> connectedDevices = AdbService.GetCurrentDevices();

            foreach (DeviceModel device in connectedDevices)
            {
                FillBaseDeviceInfo(device);
                FillConfigInfo(device);
            }

            _devicePropertyService.GetPropertyAndLicenseOfDevices(connectedDevices);

            foreach (DeviceModel device in connectedDevices)
            {
                FillConfigInfo(device);
            }

            List<DeviceModel> knownDevices = LoadKnownDevices();
            Dictionary<string, DeviceModel> devicesById = knownDevices
                .Where(device => !string.IsNullOrWhiteSpace(device.DeviceId))
                .GroupBy(device => device.DeviceId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Last(), StringComparer.OrdinalIgnoreCase);

            foreach (DeviceModel knownDevice in devicesById.Values)
            {
                knownDevice.Status = DeviceStatus.Offline;
                FillConfigInfo(knownDevice);
            }

            foreach (DeviceModel connectedDevice in connectedDevices)
            {
                devicesById[connectedDevice.DeviceId] = connectedDevice;
            }

            _devices = devicesById.Values.ToList();

            // Do not replace the registry with a transient/partial ADB result. The
            // union keeps every device seen successfully and lets the UI retain its
            // screen slot while that device is disconnected.
            if (connectedDevices.Count > 0)
            {
                SaveKnownDevices(_devices);
            }
        }

        public bool DeleteOfflineDevice(string deviceId)
        {
            lock (_lock)
            {
                DeviceModel? currentDevice = AdbService.GetCurrentDevices().FirstOrDefault(device =>
                    string.Equals(device.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase)
                );

                if (currentDevice?.Status == DeviceStatus.Online)
                {
                    throw new InvalidOperationException("Không thể xoá thiết bị đang online");
                }

                _devices.RemoveAll(device =>
                    string.Equals(device.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase)
                );

                return _localDeviceService.DeleteDevice(deviceId);
            }
        }

        public int DeleteAllOfflineDevices()
        {
            lock (_lock)
            {
                HashSet<string> onlineDeviceIds = AdbService.GetCurrentDevices()
                    .Where(device => device.Status == DeviceStatus.Online)
                    .Select(device => device.DeviceId)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                List<string> offlineDeviceIds = LoadKnownDevices()
                    .Where(device => !onlineDeviceIds.Contains(device.DeviceId))
                    .Select(device => device.DeviceId)
                    .ToList();

                _devices.RemoveAll(device => !onlineDeviceIds.Contains(device.DeviceId));

                return _localDeviceService.DeleteDevices(offlineDeviceIds);
            }
        }

        private List<DeviceModel> LoadKnownDevices()
        {
            return _localDeviceService.GetAllDevice();
        }

        private void SaveKnownDevices(List<DeviceModel> devices)
        {
            _localDeviceService.SaveAllDevice(devices);
        }

        public void UpdateDeviceInfoAfterChange(DeviceModel deviceModel, DeviceModel tempInfo)
        {
            lock (_lock)
            {
                deviceModel.Brand = tempInfo.Brand;
                deviceModel.Model = tempInfo.Model;
                deviceModel.Release = tempInfo.Release;
                deviceModel.AndroidId = tempInfo.AndroidId;

                deviceModel.Imei = tempInfo.Imei;
                deviceModel.Imei1 = tempInfo.Imei1;

                deviceModel.SimOperatorNumeric = tempInfo.SimOperatorNumeric;
                deviceModel.ICCID = tempInfo.ICCID;
                deviceModel.IMSI = tempInfo.IMSI;
                deviceModel.SimPhoneNumber = tempInfo.SimPhoneNumber;
                deviceModel.SimOperatorCountry = tempInfo.SimOperatorCountry;
                deviceModel.SimOperatorName = tempInfo.SimOperatorName;

                deviceModel.Latitude = tempInfo.Latitude;
                deviceModel.Longitude = tempInfo.Longitude;
                deviceModel.Timezone = tempInfo.Timezone;
                deviceModel.CountryCode = tempInfo.CountryCode;

                deviceModel.WifiSSID = tempInfo.WifiSSID;
                deviceModel.WifiMacAddress = tempInfo.WifiMacAddress;
                deviceModel.BlueToothMacAddress = tempInfo.BlueToothMacAddress;

                deviceModel.Board = tempInfo.Board;
                deviceModel.Hardware = tempInfo.Hardware;
                deviceModel.Manufacturer = tempInfo.Manufacturer;
                deviceModel.Product = tempInfo.Product;
                deviceModel.Platform = tempInfo.Platform;
                deviceModel.Bootloader = tempInfo.Bootloader;

                deviceModel.Fingerprint = tempInfo.Fingerprint;
                deviceModel.SDK = tempInfo.SDK;
                deviceModel.SecurityPath = tempInfo.SecurityPath;
                deviceModel.BuildDescription = tempInfo.BuildDescription;
                deviceModel.BuildId = tempInfo.BuildId;
                deviceModel.BuildDisplayId = tempInfo.BuildDisplayId;
                deviceModel.BuildIncremental = tempInfo.BuildIncremental;
                deviceModel.BuildHost = tempInfo.BuildHost;
                deviceModel.BuildDate = tempInfo.BuildDate;
                deviceModel.BuildDateUtc = tempInfo.BuildDateUtc;
                deviceModel.BuildFlavor = tempInfo.BuildFlavor;
                deviceModel.Tags = tempInfo.Tags;
            }
        }

        private static void FillBaseDeviceInfo(DeviceModel device)
        {
            device.PhoneType = AdbService.GetPhoneTypeV2(device.DeviceId, device.Status);
            device.OriginOS = AdbService.GetOriginOS(device.PhoneType);
            device.PassSafetyNetStr = AdbService.GetPassSafetyNetStr(device.PhoneType);
            device.SerialNo = device.DeviceId;
        }

        private void FillConfigInfo(DeviceModel device)
        {
            DeviceConfigModel config = _deviceConfigService.LoadConfigForDevice(device.DeviceId);

            device.Note = config.NoteDevice;
            device.BackupPackges = config.Backup_Packages?.ToList() ?? new List<string>();

            if (!string.IsNullOrWhiteSpace(config.CountryCode))
            {
                device.CountryCode = config.CountryCode;
                device.SimOperatorCountry = config.CountryCode;
            }

            if (!string.IsNullOrWhiteSpace(config.CarrierName))
            {
                device.SimOperatorName = config.CarrierName;
            }
        }
    }
}
