using H2.Server.Android.Enums;
using H2.Server.Android.Helpers;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Requests.Devices;
using H2.Server.Android.Services.RandomInfo;
using H2.Server.Android.Utils;

namespace H2.Server.Android.Services.Devices
{
    public class DeviceRandomService
    {
        private readonly OfflinePhoneDataService _phoneDataOffline;

        public DeviceRandomService(
            OfflinePhoneDataService phoneDataOffline
        )
        {
            _phoneDataOffline = phoneDataOffline;
        }

        public async Task<DeviceModel?> RandomDeviceInfoAsync(
            DeviceModel currentDevice,
            RandomDeviceRequest request,
            Func<DeviceActionStatus, string?, Task>? onStatusChanged = null
        )
        {
            if (currentDevice == null)
            {
                return null;
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.RandomInfo);

            string deviceId = currentDevice.DeviceId;
            string safetyNetStr = currentDevice.PassSafetyNetStr ?? string.Empty;

            DeviceModel? randomInfo;

            if (request.IsAutoRandom)
            {
                string? targetBrand = RandomService.ListBrand.Any(brand => brand.Equals(
                    request.Brand?.Trim(),
                    StringComparison.OrdinalIgnoreCase
                ))
                    ? request.Brand!.Trim()
                    : null;

                randomInfo = DeviceBuildRandomService.BuildFullRandomDevice(
                    currentDevice,
                    targetBrand
                );
            }
            else
            {
                randomInfo = await _phoneDataOffline.GetRandomSamsungDeviceV2New(
                    deviceId,
                    request.Brand?.Trim() ?? string.Empty,
                    request.Model?.Trim() ?? string.Empty,
                    request.Release?.Trim() ?? string.Empty,
                    safetyNetStr
                );
            }

            if (randomInfo == null)
            {
                string errorMessage = request.IsAutoRandom
                ? "Random tự động lỗi (không thể tự động sinh dữ liệu)"
                : "Không tìm thấy dữ liệu mẫu trong DB";
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    DeviceActionStatus.RandomInfoFail,
                   errorMessage
                );

                return null;
            }

            randomInfo.DeviceId = currentDevice.DeviceId;
            randomInfo.PhoneType = currentDevice.PhoneType;
            randomInfo.OriginOS = currentDevice.OriginOS;
            randomInfo.PassSafetyNetStr = safetyNetStr;
            randomInfo.SerialNo = RandomService.GenerateSerialNo();

            SimCarrier? simCarrier = CarrierOptionService.FindCarrier(request);

            string countryIso = simCarrier?.CountryIso
                ?? request.CountryCode?.Trim().ToLower()
                ?? string.Empty;

            Culture? culture = !string.IsNullOrWhiteSpace(countryIso)
                ? CultureService.GetByCountryCode(countryIso)
                : null;

            if (request.IsFakeSim && simCarrier?.Attribute is CarrierAttribute attribute)
            {
                string mcc = attribute.Mcc;
                string mnc = attribute.Mnc;

                string finalMcc = mcc;
                string finalMnc = mnc;
                string finalSimCode = mcc + mnc;

                if (!string.IsNullOrWhiteSpace(request.FixedSimCode))
                {
                    finalSimCode = request.FixedSimCode.Trim();

                    if (finalSimCode.Length >= 5)
                    {
                        finalMcc = finalSimCode.Substring(0, 3);
                        finalMnc = finalSimCode.Substring(3);
                    }
                }

                randomInfo.SimOperatorNumeric = finalSimCode;
                randomInfo.IMSI = RandomService.GenerateIMSI(finalMcc, finalMnc);
                randomInfo.ICCID = RandomService.GenerateICCID(simCarrier.CountryCode);
                randomInfo.SimPhoneNumber = RandomService.GeneratePhoneNumber(simCarrier);
                randomInfo.EID = RandomService.GenerateEID(simCarrier.CountryCode);
                randomInfo.SimOperatorCountry = simCarrier.CountryIso;
                randomInfo.SimOperatorName = simCarrier.Name;
            }
            else
            {
                randomInfo.SimOperatorNumeric = string.Empty;
                randomInfo.IMSI = string.Empty;
                randomInfo.ICCID = string.Empty;
                randomInfo.SimPhoneNumber = string.Empty;
                randomInfo.EID = string.Empty;
                randomInfo.SimOperatorCountry = string.Empty;
                randomInfo.SimOperatorName = string.Empty;
            }

            randomInfo.CountryCode = countryIso;

            if (request.IsChangeTimeZone && culture != null)
            {
                randomInfo.Timezone = culture.TimeZone;
                randomInfo.Language = culture.Language;
                randomInfo.LocaleLanguage = CultureService.GetAndroidLanguage(countryIso);
                randomInfo.LocaleCountry = CultureService.GetAndroidCountry(countryIso);
            }
            else
            {
                randomInfo.Timezone = string.Empty;
                randomInfo.Language = string.Empty;
                randomInfo.LocaleLanguage = string.Empty;
                randomInfo.LocaleCountry = string.Empty;
            }

            randomInfo.WifiSSID = request.IsUseManualWifiName
                ? request.WifiName?.Trim() ?? string.Empty
                : RandomService.GenerateSSID();

            randomInfo.AndroidId = RandomService.RandomAndroidId();

            if (request.IsFakeWifiMacAddress)
            {
                randomInfo.WifiMacAddress = RandomService.GenerateWifiMacAddress();
                randomInfo.BSSID = RandomService.GenerateBSSID();
            }
            else
            {
                randomInfo.WifiMacAddress = string.Empty;
                randomInfo.BSSID = string.Empty;
            }

            if (request.IsFakeDeviceMacAddress)
            {
                randomInfo.PhoneMacAddress = RandomService.GeneratePhoneMacAddress();
                randomInfo.BlueToothMacAddress = RandomService.GenerateBluetoothMacAddress();
            }
            else
            {
                randomInfo.PhoneMacAddress = string.Empty;
                randomInfo.BlueToothMacAddress = string.Empty;
            }

            if (
                request.IsFakeLocation &&
                !string.IsNullOrWhiteSpace(countryIso) &&
                randomInfo.PhoneType != PhoneType.XiaoMiA1
            )
            {
                List<Location> locations = LocationService.GetLocations();

                Location? location = LocationService.GetByCountry(
                    countryIso,
                    locations
                );

                randomInfo.Latitude = location?.Latitude ?? string.Empty;
                randomInfo.Longitude = location?.Longitude ?? string.Empty;
            }
            else
            {
                randomInfo.Latitude = string.Empty;
                randomInfo.Longitude = string.Empty;
            }

            RandomService.NormalizeBuildDate(randomInfo);



            (randomInfo.Imei, randomInfo.Imei1) =
                RandomService.GenerateImeiPair(randomInfo.Brand);

            Gpu? gpuInfo = GpuService.RandomGpu(randomInfo.Manufacturer);
            if (gpuInfo != null)
            {
                randomInfo.Gpu = $"{gpuInfo.GLVendor}|{gpuInfo.GLRenderer}";
                randomInfo.GLVendor = gpuInfo.GLVendor;
                randomInfo.GLRenderer = gpuInfo.GLRenderer;
            }

            randomInfo.RadioVersion = RandomService.GenerateRadioVersion(
                randomInfo.Brand,
                randomInfo.Model,
                randomInfo.Baseband
            );

            randomInfo.Gaid = StringUtils.NormalizeEmpty(randomInfo.Gaid);

            if (string.IsNullOrEmpty(randomInfo.Gaid))
            {
                randomInfo.Gaid = RandomService.RandomGAID();
            }

            randomInfo.Gsf = StringUtils.NormalizeEmpty(randomInfo.Gsf);

            if (string.IsNullOrEmpty(randomInfo.Gsf))
            {
                randomInfo.Gsf = RandomService.RandomGSF();
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.RandomInfoSuccess);

            return randomInfo;
        }


    }
}
