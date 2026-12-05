using H2.Android.Core.BuildProp;
using H2.Android.Core.Enums;
using H2.Android.Core.Models.Devices;
using H2.Android.Core.Models.RandomInfo;
using H2.Android.Core.Services.Android;
using H2.Android.Core.Services.RandomInfo;
using H2.Android.Core.Utils;

namespace H2.Android.Core.Services.Devices
{
    public class DevicePropertyService
    {
        private readonly PhoneDataOffline _phoneDataOffline;

        public DevicePropertyService(
            PhoneDataOffline phoneDataOffline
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
            deviceModel.SystemProperties = ADBService.GetSystemProperties(deviceModel.DeviceId);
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
                imei = ADBService.GetSetting(Constants.GlobalAndroidSettings.IMEI0, deviceModel.DeviceId);
                imei1 = ADBService.GetSetting(Constants.GlobalAndroidSettings.IMEI1, deviceModel.DeviceId);
                androidId = ADBService.GetSetting(Constants.GlobalAndroidSettings.ANDROID_ID, deviceModel.DeviceId);

                simOperatorNumeric = ADBService.GetSetting(Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NUMERIC, deviceModel.DeviceId);
                iccid = ADBService.GetSetting(Constants.GlobalAndroidSettings.ICCID, deviceModel.DeviceId);
                imsi = ADBService.GetSetting(Constants.GlobalAndroidSettings.IMSI, deviceModel.DeviceId);
                simPhoneNumber = ADBService.GetSetting(Constants.GlobalAndroidSettings.SIM_PHONE_NUMBER, deviceModel.DeviceId);

                wifiSSID = GetProp(deviceModel, BuildKeys.Common.LINEAGE_SSID);
            }
            else
            {
                string miInfoFolder = ADBService.FindMiInfoFolder(deviceModel.DeviceId);

                imei = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/imei0", deviceModel.DeviceId);
                imei1 = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/imei1", deviceModel.DeviceId);
                androidId = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/android_id", deviceModel.DeviceId);

                simOperatorNumeric = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/network_numeric", deviceModel.DeviceId);
                iccid = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/iccid", deviceModel.DeviceId);
                imsi = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/imsi", deviceModel.DeviceId);
                simPhoneNumber = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/phone_number", deviceModel.DeviceId);
                wifiSSID = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/ssid", deviceModel.DeviceId);
                latitude = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/latitude", deviceModel.DeviceId);
                longitude = ADBService.GetInfoFromMiInfoFolder(miInfoFolder + "/longitude", deviceModel.DeviceId);
            }

            deviceModel.Imei = string.IsNullOrEmpty(imei)
                ? ADBService.GetPhoneInfo(deviceModel.DeviceId, 3, "i32 0")
                : imei;

            deviceModel.Imei1 = string.IsNullOrEmpty(imei1)
                ? ADBService.GetPhoneInfo(deviceModel.DeviceId, 3, "i32 1")
                : imei1;

            deviceModel.AndroidId = string.IsNullOrEmpty(androidId)
                ? ADBService.GetSetting(Constants.GlobalAndroidSettings.ANDROID_ID, deviceModel.DeviceId)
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
            ADBCommandService.RunDeviceCommand("shell twrp mount /system", deviceModel.DeviceId);
            ADBCommandService.RunDeviceCommand("shell twrp mount /data", deviceModel.DeviceId);

            DeviceModel? deviceInfo = ADBService.GetDeviceModelFromMiInfoFolder(deviceModel.DeviceId);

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
