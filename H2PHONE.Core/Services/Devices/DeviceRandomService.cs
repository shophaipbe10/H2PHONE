using H2PHONE.Core.Enums;
using H2PHONE.Core.Helpers;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Models.RandomInfo;
using H2PHONE.Core.Requests.Devices;
using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Utils;

namespace H2PHONE.Core.Services.Devices
{
    public class DeviceRandomService
    {
        private readonly PhoneDataOffline _phoneDataOffline;

        public DeviceRandomService(
            PhoneDataOffline phoneDataOffline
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

            DeviceModel? randomInfo = await _phoneDataOffline.GetRandomSamsungDeviceV2New(
                deviceId,
                request.Brand?.Trim() ?? string.Empty,
                request.Model?.Trim() ?? string.Empty,
                request.Release?.Trim() ?? string.Empty,
                safetyNetStr
            );

            if (randomInfo == null)
            {
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    DeviceActionStatus.RandomInfoFail,
                    "Không tìm thấy dữ liệu mẫu trong DB"
                );

                return null;
            }

            randomInfo.DeviceId = currentDevice.DeviceId;
            randomInfo.PhoneType = currentDevice.PhoneType;
            randomInfo.OriginOS = currentDevice.OriginOS;
            randomInfo.PassSafetyNetStr = currentDevice.PassSafetyNetStr;

            ApplyRandomOptions(randomInfo, request);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.RandomInfoSuccess);

            return randomInfo;
        }

        private void ApplyRandomOptions(DeviceModel randomInfo, RandomDeviceRequest request)
        {
            SimCarrier? simCarrier = FindCarrier(request);

            string countryIso = simCarrier?.CountryIso
                ?? request.CountryCode?.Trim().ToLower()
                ?? string.Empty;

            Culture? culture = !string.IsNullOrWhiteSpace(countryIso)
                ? CultureService.GetByCountryCode(countryIso)
                : null;

            if (request.IsFakeSim && simCarrier != null)
            {
                string mcc = simCarrier.Attribute.Mcc;
                string mnc = simCarrier.Attribute.Mnc;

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
                randomInfo.ICCID = RandomService.generateICCID(simCarrier.CountryCode);
                randomInfo.SimPhoneNumber = RandomService.generatePhoneNumber(simCarrier);
                randomInfo.EID = RandomService.generateEID(simCarrier.CountryCode);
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
                : RandomService.generateSSID();

            randomInfo.AndroidId = RandomService.getRandomStringHex16Digit();

            if (request.IsFakeWifiMacAddress)
            {
                randomInfo.WifiMacAddress = RandomService.generateWifiMacAddress();
                randomInfo.BSSID = RandomService.generateWifiMacAddress();
            }
            else
            {
                randomInfo.WifiMacAddress = string.Empty;
                randomInfo.BSSID = string.Empty;
            }

            if (request.IsFakeDeviceMacAddress)
            {
                randomInfo.PhoneMacAddress = RandomService.generateWifiMacAddress();
                randomInfo.BlueToothMacAddress = RandomService.generateMacAddress();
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

            NormalizeBuildDate(randomInfo);

            RandomizeImei(randomInfo);

            ApplyGpuInfo(randomInfo, true);

            randomInfo.RadioVersion = RandomService.generateRadioVersion();

            randomInfo.Gaid = StringUtils.NormalizeEmpty(randomInfo.Gaid);

            if (string.IsNullOrEmpty(randomInfo.Gaid))
            {
                randomInfo.Gaid = Guid.NewGuid().ToString();
            }

            randomInfo.Gsf = StringUtils.NormalizeEmpty(randomInfo.Gsf);

            if (string.IsNullOrEmpty(randomInfo.Gsf))
            {
                randomInfo.Gsf = RandomService.getRandomStringHex16Digit();
            }
        }

        private static void NormalizeBuildDate(DeviceModel randomInfo)
        {
            randomInfo.BuildDateUtc = StringUtils.NormalizeEmpty(randomInfo.BuildDateUtc);
            randomInfo.BuildDate = StringUtils.NormalizeEmpty(randomInfo.BuildDate);

            if (string.IsNullOrEmpty(randomInfo.BuildDateUtc))
            {
                return;
            }

            if (randomInfo.BuildDateUtc.Length > 10)
            {
                randomInfo.BuildDateUtc = randomInfo.BuildDateUtc.Substring(0, 10);
            }
            else if (randomInfo.BuildDateUtc.Length < 10)
            {
                randomInfo.BuildDateUtc = randomInfo.BuildDateUtc.PadRight(10, '0');
            }

            if (!string.IsNullOrEmpty(randomInfo.BuildDate))
            {
                return;
            }

            if (long.TryParse(randomInfo.BuildDateUtc, out long buildDateUtc))
            {
                randomInfo.BuildDate = DateTimeOffset
                    .FromUnixTimeSeconds(buildDateUtc)
                    .DateTime
                    .ToString("ddd MMM dd HH:mm:ss UTC yyyy");
            }
        }

        private static void RandomizeImei(DeviceModel randomInfo)
        {
            string imeiSource = StringUtils.NormalizeEmpty(randomInfo.Imei);

            if (string.IsNullOrEmpty(imeiSource))
            {
                imeiSource = BrandIMEIService.GetIMEIFromBrand(randomInfo.Brand);
            }

            string imeiBase = imeiSource
                .Split('|', StringSplitOptions.RemoveEmptyEntries)
                .OrderBy(_ => Guid.NewGuid().ToString())
                .FirstOrDefault() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(imeiBase) || imeiBase.Length < 8)
            {
                randomInfo.Imei = string.Empty;
                randomInfo.Imei1 = string.Empty;
                return;
            }

            randomInfo.Imei = RandomService.RandomImei(imeiBase.Substring(0, 8));

            if (!string.IsNullOrEmpty(randomInfo.Imei) && randomInfo.Imei.Length > 3)
            {
                randomInfo.Imei1 = RandomService.RandomImei(
                    randomInfo.Imei.Substring(0, randomInfo.Imei.Length - 3)
                );
            }
        }

        private static void ApplyGpuInfo(DeviceModel randomInfo, bool isRandom = false)
        {
            if (!isRandom)
            {
                string gpu = StringUtils.NormalizeEmpty(randomInfo.Gpu);

                if (!string.IsNullOrEmpty(gpu))
                {
                    string[] parts = gpu.Split('|', StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length == 2)
                    {
                        randomInfo.GLVendor = parts[0].Trim();
                        randomInfo.GLRenderer = parts[1].Trim();
                        return;
                    }
                }
            }

            GPU? gpuInfo = GPUService.ListGPUInfo(randomInfo.Manufacturer);

            if (gpuInfo != null)
            {
                randomInfo.GLVendor = gpuInfo.GLVendor;
                randomInfo.GLRenderer = gpuInfo.GLRenderer;
            }
        }

        private static SimCarrier? FindCarrier(RandomDeviceRequest request)
        {
            List<SimCarrier> carriers = CarrierOptionService
                .GetCarriers()
                .Where(x => x.Attribute != null)
                .ToList();

            if (carriers.Count == 0)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(request.CountryCode))
            {
                List<SimCarrier> byCountry = carriers
                    .Where(x => x.CountryIso.Equals(
                        request.CountryCode,
                        StringComparison.OrdinalIgnoreCase
                    ))
                    .ToList();

                if (byCountry.Count > 0)
                {
                    if (request.IsRandomCarrier)
                    {
                        return byCountry[Random.Shared.Next(byCountry.Count)];
                    }

                    SimCarrier? selectedCarrier = byCountry.FirstOrDefault(x =>
                        (
                            string.IsNullOrEmpty(request.CarrierName) ||
                            x.Name.Equals(request.CarrierName, StringComparison.OrdinalIgnoreCase)
                        ) &&
                        (
                            string.IsNullOrEmpty(request.CarrierMnc) ||
                            x.Attribute!.Mnc.Equals(request.CarrierMnc, StringComparison.OrdinalIgnoreCase)
                        )
                    );

                    return selectedCarrier ?? byCountry[0];
                }
            }

            if (request.IsRandomCarrier)
            {
                return carriers[Random.Shared.Next(carriers.Count)];
            }

            return carriers.FirstOrDefault(x =>
                (
                    string.IsNullOrEmpty(request.CarrierName) ||
                    x.Name.Equals(request.CarrierName, StringComparison.OrdinalIgnoreCase)
                ) &&
                (
                    string.IsNullOrEmpty(request.CarrierMnc) ||
                    x.Attribute!.Mnc.Equals(request.CarrierMnc, StringComparison.OrdinalIgnoreCase)
                )
            );
        }

      
    }
}