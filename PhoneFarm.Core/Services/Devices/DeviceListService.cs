using PhoneFarm.Core.Models.Devices;
using PhoneFarm.Core.Services.ADB;

namespace PhoneFarm.Core.Services.Devices
{
    public class DeviceListService
    {
        private readonly DevicePropertyService _devicePropertyService;
        private readonly DeviceConfigService _deviceConfigService;

        private readonly object _lock = new();
        private List<DeviceModel> _devices = new();

        public DeviceListService(
            DevicePropertyService devicePropertyService,
            DeviceConfigService deviceConfigService)
        {
            _devicePropertyService = devicePropertyService;
            _deviceConfigService = deviceConfigService;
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
                    List<DeviceModel> currentDevices = ADBService.getCurrentDevices();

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
                    DeviceModel? currentStatusDevice = ADBService
                        .getCurrentDevices()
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
            List<DeviceModel> devices = ADBService.getCurrentDevices();

            foreach (DeviceModel device in devices)
            {
                FillBaseDeviceInfo(device);
                FillConfigInfo(device);
            }

            _devicePropertyService.GetPropertyAndLicenseOfDevices(devices);

            foreach (DeviceModel device in devices)
            {
                FillConfigInfo(device);
            }

            _devices = devices;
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
            device.PhoneType = ADBService.GetPhoneTypeV2(device.DeviceId, device.Status);
            device.OriginOS = ADBService.GetOriginOS(device.PhoneType);
            device.PassSafetyNetStr = ADBService.GetPassSafetyNetStr(device.PhoneType);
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