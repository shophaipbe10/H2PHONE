using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Models.RandomInfo;
using H2PHONE.Core.Utils;

namespace H2PHONE.Core.Services.RandomInfo.V2
{
    public static class RandomServiceV2
    {
        private static readonly string[] SamsungWifiPrefixes = ["d8:9b:3b", "38:e6:0a", "88:83:a2"];
        private static readonly string[] XiaomiWifiPrefixes = ["9c:5f:5a", "50:8f:4c", "64:09:80"];

        public static DeviceModel CreateFullDevice(string? brand)
        {
            DeviceModel device = RandomDeviceProfile(brand);

            RandomBuildInfo(device);
            RandomImei(device);
            device.AndroidId = RandomAndroidId();
            device.Gaid = RandomGaid();
            device.Gsf = RandomGsf();
            device.WifiMacAddress = RandomMacAddress(device.Brand);
            device.BlueToothMacAddress = RandomMacAddress(device.Brand);
            device.PhoneMacAddress = RandomMacAddress(device.Brand);
            device.BSSID = RandomMacAddress(device.Brand);

            NormalizeDevice(device);

            if (!ValidateDevice(device, out string error))
            {
                throw new InvalidOperationException(error);
            }

            return device;
        }

        public static DeviceModel RandomDeviceProfile(string? brand)
        {
            string normalizedBrand = brand?.Trim().ToLowerInvariant() ?? string.Empty;

            if (string.IsNullOrEmpty(normalizedBrand))
            {
                normalizedBrand = Random.Shared.Next(2) == 0 ? "samsung" : "xiaomi";
            }

            return normalizedBrand switch
            {
                "xiaomi" or "redmi" or "poco" => CreateXiaomiMi8Profile(),
                _ => CreateSamsungA520FProfile()
            };
        }

        public static void RandomBuildInfo(DeviceModel device)
        {
            DateTimeOffset minimumDate = DateTimeOffset.TryParse(
                device.SecurityPath,
                out DateTimeOffset securityPatch
            )
                ? securityPatch
                : new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);

            DateTimeOffset maximumDate = minimumDate.AddMonths(5);
            long range = maximumDate.ToUnixTimeSeconds() - minimumDate.ToUnixTimeSeconds();
            long timestamp = minimumDate.ToUnixTimeSeconds() + Random.Shared.NextInt64(Math.Max(1, range));
            DateTimeOffset buildDate = DateTimeOffset.FromUnixTimeSeconds(timestamp);

            device.BuildDateUtc = timestamp.ToString();
            device.BuildDate = buildDate.UtcDateTime.ToString("ddd MMM dd HH:mm:ss 'UTC' yyyy");
        }

        public static void RandomImei(DeviceModel device)
        {
            string tac = device.Brand.Equals("Xiaomi", StringComparison.OrdinalIgnoreCase)
                ? "86793103"
                : "35865108";

            device.Imei = RandomService.RandomImei(tac);
            device.Imei1 = RandomService.RandomImei(tac);

            while (device.Imei1 == device.Imei)
            {
                device.Imei1 = RandomService.RandomImei(tac);
            }
        }

        public static string RandomAndroidId() => RandomHex(16).ToLowerInvariant();

        public static string RandomGaid() => Guid.NewGuid().ToString();

        public static string RandomGsf() => RandomHex(16).ToLowerInvariant();

        public static string RandomMacAddress(string? brand)
        {
            string[] prefixes = brand?.Trim().ToLowerInvariant() switch
            {
                "xiaomi" or "redmi" or "poco" => XiaomiWifiPrefixes,
                _ => SamsungWifiPrefixes
            };

            string prefix = prefixes[Random.Shared.Next(prefixes.Length)];

            return $"{prefix}:{Random.Shared.Next(256):x2}:{Random.Shared.Next(256):x2}:{Random.Shared.Next(256):x2}";
        }

        public static void RandomSim(DeviceModel device, SimCarrier carrier, string? fixedSimCode = null)
        {
            string simCode = string.IsNullOrWhiteSpace(fixedSimCode)
                ? carrier.Attribute!.Mcc + carrier.Attribute.Mnc
                : fixedSimCode.Trim();

            string mcc = simCode.Length >= 3 ? simCode[..3] : carrier.Attribute!.Mcc;
            string mnc = simCode.Length > 3 ? simCode[3..] : carrier.Attribute!.Mnc;

            device.SimOperatorNumeric = simCode;
            device.IMSI = RandomService.GenerateIMSI(mcc, mnc);
            device.ICCID = RandomService.GenerateICCID(carrier.CountryCode);
            device.EID = RandomService.GenerateEID(carrier.CountryCode);
            device.SimPhoneNumber = RandomService.GeneratePhoneNumber(carrier);
            device.SimOperatorCountry = carrier.CountryIso;
            device.SimOperatorName = carrier.Name;
        }

        public static void RandomLocation(DeviceModel device, string countryIso)
        {
            Location? location = LocationService.GetByCountry(
                countryIso,
                LocationService.GetLocations()
            );

            device.Latitude = location?.Latitude ?? string.Empty;
            device.Longitude = location?.Longitude ?? string.Empty;
        }

        public static void NormalizeDevice(DeviceModel device)
        {
            device.Brand = StringUtils.NormalizeEmpty(device.Brand);
            device.Manufacturer = StringUtils.NormalizeEmpty(device.Manufacturer);
            device.Model = StringUtils.NormalizeEmpty(device.Model);
            device.Gpu = StringUtils.NormalizeEmpty(device.Gpu);

            string[] gpuParts = device.Gpu.Split('|', StringSplitOptions.RemoveEmptyEntries);

            if (gpuParts.Length == 2)
            {
                device.GLVendor = gpuParts[0].Trim();
                device.GLRenderer = gpuParts[1].Trim();
            }
        }

        public static bool ValidateDevice(DeviceModel device, out string error)
        {
            if (string.IsNullOrWhiteSpace(device.Brand) ||
                string.IsNullOrWhiteSpace(device.Model) ||
                string.IsNullOrWhiteSpace(device.Fingerprint))
            {
                error = "Profile V2 thiếu brand, model hoặc fingerprint.";
                return false;
            }

            if (!device.Fingerprint.Contains(device.Brand, StringComparison.OrdinalIgnoreCase))
            {
                error = "Fingerprint không khớp brand của profile V2.";
                return false;
            }

            error = string.Empty;
            return true;
        }

        private static string RandomHex(int length)
        {
            const string chars = "0123456789ABCDEF";
            return new string(Enumerable.Range(0, length)
                .Select(_ => chars[Random.Shared.Next(chars.Length)])
                .ToArray());
        }

        private static DeviceModel CreateSamsungA520FProfile() => new()
        {
            Brand = "samsung",
            Manufacturer = "samsung",
            Model = "SM-A520F",
            Code = "a5y17lte",
            Product = "a5y17ltexx",
            Board = "exynos7880",
            Hardware = "samsungexynos7880",
            Platform = "universal7880",
            Release = "8.0.0",
            SDK = "26",
            SecurityPath = "2019-09-01",
            Baseband = "A520FXXSBCSIE",
            Bootloader = "A520FXXSBCSIE",
            Fingerprint = "samsung/a5y17ltexx/a5y17lte:8.0.0/R16NW/A520FXXSBCSIE:user/release-keys",
            BuildHost = "SWDH4176",
            BuildId = "R16NW",
            BuildDisplayId = "R16NW.A520FXXSBCSIE",
            BuildIncremental = "A520FXXSBCSIE",
            BuildDescription = "a5y17ltexx-user 8.0.0 R16NW A520FXXSBCSIE release-keys",
            BuildFlavor = "a5y17ltexx-user",
            Gpu = "ARM|Mali-T830 MP3",
            Safety_net = "a19,s910,s912"
        };

        private static DeviceModel CreateXiaomiMi8Profile() => new()
        {
            Brand = "Xiaomi",
            Manufacturer = "Xiaomi",
            Model = "MI 8",
            Code = "dipper",
            Product = "dipper",
            Board = "sdm845",
            Hardware = "qcom",
            Platform = "sdm845",
            Release = "10",
            SDK = "29",
            SecurityPath = "2020-12-01",
            Baseband = "V12.5.1.0.QEACNXM",
            Bootloader = "V12.5.1.0.QEACNXM",
            Fingerprint = "Xiaomi/dipper/dipper:10/QKQ1.190828.002/V12.5.1.0.QEACNXM:user/release-keys",
            BuildHost = "xiaomi.eu",
            BuildId = "QKQ1.190828.002",
            BuildDisplayId = "QKQ1.190828.002.V12.5.1.0.QEACNXM",
            BuildIncremental = "V12.5.1.0.QEACNXM",
            BuildDescription = "dipper-user 10 QKQ1.190828.002 V12.5.1.0.QEACNXM release-keys",
            BuildFlavor = "dipper-user",
            Gpu = "Qualcomm|Adreno (TM) 630",
            Safety_net = "a19,s910,s912"
        };
    }
}
