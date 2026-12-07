using H2.Server.Android.BuildProp;
using H2.Server.Android.Enums;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Services.Adb;
using H2.Server.Android.Services.RandomInfo;
using H2.Server.Android.Utils;

namespace H2.Server.Android.Services.Devices
{
    public class DevicePropertyService
    {
        private readonly OfflinePhoneDataService _phoneDataOffline;

        public DevicePropertyService(
            OfflinePhoneDataService phoneDataOffline
        )
        {
            _phoneDataOffline = phoneDataOffline;
        }

        public void GetPropertyAndLicenseOfDevices(List<DeviceModel> devices)
        {
            try
            {
                List<Task> tasks = new();

                foreach (DeviceModel device in devices)
                {
                    DeviceModel currentDevice = device;

                    tasks.Add(Task.Run(async () =>
                    {
                        DeviceModel? deviceModel = devices.FirstOrDefault(c => c.DeviceId == currentDevice.DeviceId);

                        if (deviceModel == null)
                        {
                            return;
                        }

                        if (deviceModel.Status == DeviceStatus.Online)
                        {
                            FillOnlineDeviceInfo(deviceModel);
                        }

                        if (deviceModel.Status == DeviceStatus.Recovery)
                        {
                            FillRecoveryDeviceInfo(deviceModel);
                        }

                        deviceModel.Licenses = await _phoneDataOffline.GetActiveLicensesBySerialNo(deviceModel.DeviceId);
                    }));

                    Thread.Sleep(100);
                }

                if (tasks.Count > 0)
                {
                    Task.WaitAll(tasks.ToArray());
                }
            }
            catch (Exception ex)
            {
                foreach (DeviceModel device in devices)
                {
                    device.Licenses = null;
                }

                Console.WriteLine(ex.Message);
            }
        }

        private static void FillOnlineDeviceInfo(DeviceModel deviceModel)
        {
            deviceModel.SystemProperties = AdbService.GetSystemProperties(deviceModel.DeviceId);
            deviceModel.SerialNo = deviceModel.DeviceId;

            FillBuildProperties(deviceModel);

            string imei = string.Empty;
            string imei1 = string.Empty;
            string androidId = string.Empty;
            string simOperatorNumeric = string.Empty;
            string iccid = string.Empty;
            string imsi = string.Empty;
            string simPhoneNumber = string.Empty;
            string wifiSSID = string.Empty;
            string latitude = string.Empty;
            string longitude = string.Empty;

            if (deviceModel.PhoneType == PhoneType.XiaoMiA1)
            {
                imei = AdbService.GetSetting(Constants.GlobalAndroidSettings.IMEI0, deviceModel.DeviceId);
                imei1 = AdbService.GetSetting(Constants.GlobalAndroidSettings.IMEI1, deviceModel.DeviceId);
                androidId = AdbService.GetSetting(Constants.GlobalAndroidSettings.ANDROID_ID, deviceModel.DeviceId);

                simOperatorNumeric = AdbService.GetSetting(Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NUMERIC, deviceModel.DeviceId);
                iccid = AdbService.GetSetting(Constants.GlobalAndroidSettings.ICCID, deviceModel.DeviceId);
                imsi = AdbService.GetSetting(Constants.GlobalAndroidSettings.IMSI, deviceModel.DeviceId);
                simPhoneNumber = AdbService.GetSetting(Constants.GlobalAndroidSettings.SIM_PHONE_NUMBER, deviceModel.DeviceId);

                wifiSSID = GetProp(deviceModel, BuildKeys.Common.LINEAGE_SSID);
            }
            else
            {
                string miInfoFolder = AdbService.FindMiInfoFolder(deviceModel.DeviceId);

                imei = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/imei0", deviceModel.DeviceId);
                imei1 = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/imei1", deviceModel.DeviceId);
                androidId = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/android_id", deviceModel.DeviceId);

                simOperatorNumeric = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/network_numeric", deviceModel.DeviceId);
                iccid = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/iccid", deviceModel.DeviceId);
                imsi = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/imsi", deviceModel.DeviceId);
                simPhoneNumber = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/phone_number", deviceModel.DeviceId);
                wifiSSID = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/ssid", deviceModel.DeviceId);
                latitude = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/latitude", deviceModel.DeviceId);
                longitude = AdbService.GetInfoFromMiInfoFolder(miInfoFolder + "/longitude", deviceModel.DeviceId);
            }

            deviceModel.Imei = string.IsNullOrEmpty(imei)
                ? AdbService.GetPhoneInfo(deviceModel.DeviceId, 3, "i32 0")
                : imei;

            deviceModel.Imei1 = string.IsNullOrEmpty(imei1)
                ? AdbService.GetPhoneInfo(deviceModel.DeviceId, 3, "i32 1")
                : imei1;

            deviceModel.AndroidId = string.IsNullOrEmpty(androidId)
                ? AdbService.GetSetting(Constants.GlobalAndroidSettings.ANDROID_ID, deviceModel.DeviceId)
                : androidId;

            deviceModel.SimOperatorNumeric = simOperatorNumeric;
            deviceModel.ICCID = iccid;
            deviceModel.IMSI = imsi;
            deviceModel.SimPhoneNumber = simPhoneNumber;
            deviceModel.WifiSSID = wifiSSID;
            deviceModel.Latitude = latitude;
            deviceModel.Longitude = longitude;

            FillCarrierInfo(deviceModel);
        }

        private static void FillRecoveryDeviceInfo(DeviceModel deviceModel)
        {
            AdbCommandService.RunDeviceCommand("shell twrp mount /system", deviceModel.DeviceId);
            AdbCommandService.RunDeviceCommand("shell twrp mount /data", deviceModel.DeviceId);

            DeviceModel? deviceInfo = AdbService.GetDeviceModelFromMiInfoFolder(deviceModel.DeviceId);

            if (deviceInfo == null)
            {
                return;
            }

            PhoneType phoneType = deviceModel.PhoneType;
            int originOS = deviceModel.OriginOS;
            string passSafetyNetStr = deviceModel.PassSafetyNetStr;

            PropertyCopier<DeviceModel, DeviceModel>.Copy(deviceInfo, deviceModel);

            deviceModel.SystemProperties = new Dictionary<string, string>
            {
                { BuildKeys.Common.PRODUCT_BRAND, deviceInfo.Brand },
                { BuildKeys.Common.PRODUCT_MODEL, deviceInfo.Model },
                { BuildKeys.Common.BUILD_VERSION_RELEASE, deviceInfo.Release }
            };

            deviceModel.PhoneType = phoneType;
            deviceModel.OriginOS = originOS;
            deviceModel.PassSafetyNetStr = passSafetyNetStr;

            FillCarrierInfo(deviceModel);
        }

        private static void FillBuildProperties(DeviceModel deviceModel)
        {
            deviceModel.Brand = GetProp(deviceModel, BuildKeys.Common.PRODUCT_BRAND);
            deviceModel.Model = GetProp(deviceModel, BuildKeys.Common.PRODUCT_MODEL);
            deviceModel.Release = GetProp(deviceModel, BuildKeys.Common.BUILD_VERSION_RELEASE);

            deviceModel.Manufacturer = GetProp(deviceModel, "ro.product.manufacturer");
            deviceModel.Product = GetProp(deviceModel, "ro.product.name");
            deviceModel.Board = GetProp(deviceModel, "ro.product.board");
            deviceModel.Hardware = GetProp(deviceModel, "ro.hardware");
            deviceModel.Platform = GetProp(deviceModel, "ro.board.platform");
            deviceModel.Bootloader = GetProp(deviceModel, "ro.bootloader");

            deviceModel.Fingerprint = GetProp(deviceModel, "ro.build.fingerprint");
            deviceModel.SDK = GetProp(deviceModel, "ro.build.version.sdk");
            deviceModel.SecurityPath = GetProp(deviceModel, "ro.build.version.security_patch");
            deviceModel.BuildId = GetProp(deviceModel, "ro.build.id");
            deviceModel.BuildDisplayId = GetProp(deviceModel, "ro.build.display.id");
            deviceModel.BuildIncremental = GetProp(deviceModel, "ro.build.version.incremental");
            deviceModel.BuildDescription = GetProp(deviceModel, "ro.build.description");
            deviceModel.BuildHost = GetProp(deviceModel, "ro.build.host");
            deviceModel.BuildDate = GetProp(deviceModel, "ro.build.date");
            deviceModel.BuildDateUtc = GetProp(deviceModel, "ro.build.date.utc");
            deviceModel.BuildFlavor = GetProp(deviceModel, "ro.build.flavor");
            deviceModel.Tags = GetProp(deviceModel, "ro.build.tags");
        }

        private static void FillCarrierInfo(DeviceModel deviceModel)
        {
            if (string.IsNullOrWhiteSpace(deviceModel.SimOperatorNumeric))
            {
                deviceModel.CountryCode = string.Empty;
                deviceModel.SimOperatorCountry = string.Empty;
                deviceModel.SimOperatorName = string.Empty;
                return;
            }

            List<SimCarrier> carriers = CarrierOptionService
                .GetCarriers()
                .Where(x => x.Attribute != null)
                .ToList();

            SimCarrier? carrier = carriers.FirstOrDefault(x =>
                deviceModel.SimOperatorNumeric.Equals(
                    x.Attribute!.Mcc + x.Attribute.Mnc,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (carrier == null)
            {
                carrier = carriers.FirstOrDefault(x =>
                    deviceModel.SimOperatorNumeric.EndsWith(
                        x.Attribute!.Mnc,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }

            if (carrier == null)
            {
                deviceModel.CountryCode = string.Empty;
                deviceModel.SimOperatorCountry = string.Empty;
                deviceModel.SimOperatorName = string.Empty;
                return;
            }

            deviceModel.CountryCode = carrier.CountryIso;
            deviceModel.SimOperatorCountry = carrier.CountryIso;
            deviceModel.SimOperatorName = carrier.Name;
        }

        private static string GetProp(DeviceModel deviceModel, string key)
        {
            if (deviceModel.SystemProperties == null)
            {
                return string.Empty;
            }

            return deviceModel.SystemProperties.TryGetValue(key, out string? value)
                ? value ?? string.Empty
                : string.Empty;
        }
    }
}
