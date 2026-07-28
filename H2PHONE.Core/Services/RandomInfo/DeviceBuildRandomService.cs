using System.Globalization;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Models.RandomInfo;

namespace H2PHONE.Core.Services.RandomInfo;

public static class DeviceBuildRandomService
{
    public static readonly IReadOnlyList<string> ListBrand =
    [
        "samsung", "xiaomi", "oppo", "vivo", "google", "oneplus"
    ];

    public static readonly IReadOnlyList<string> ListManufacturer =
    [
        "samsung", "Xiaomi", "OPPO", "vivo", "Google", "OnePlus"
    ];

    public static DeviceModel BuildFullRandomDevice(
        DeviceModel currentDevice,
        string? targetBrand = null
    )
    {
        ArgumentNullException.ThrowIfNull(currentDevice);

        string brand = string.IsNullOrWhiteSpace(targetBrand)
            ? RandomBrand(currentDevice)
            : NormalizeBrand(targetBrand);
        string manufacturer = RandomManufacturer(brand);
        string model = RandomModel(brand);
        string baseband = RandomBaseband(brand, model);
        string board = RandomBoard();
        string code = RandomCode();
        string product = RandomProduct(code);
        string sdk = RandomSdk();
        string release = RandomRelease(sdk);
        string securityPath = RandomSecurityPath(sdk);
        long buildDateUtc = RandomBuildDateUtc(securityPath);
        string buildId = RandomBuildId(buildDateUtc);
        string buildIncremental = RandomBuildIncremental(baseband);
        string buildFlavor = RandomBuildFlavor(product);

        SimCarrier? carrier = RandomCarrier();
        Location? location = RandomLocation(carrier?.CountryIso);
        GPU? gpu = GPUService.ListGPUInfo(manufacturer);
        (string imei, string imei1) = RandomImeis(brand);

        var result = new DeviceModel
        {
            DeviceId = currentDevice.DeviceId,
            PhoneType = currentDevice.PhoneType,
            OriginOS = currentDevice.OriginOS,
            PassSafetyNetStr = currentDevice.PassSafetyNetStr,
            Safety_net = currentDevice.Safety_net,
            Note = currentDevice.Note,
            BackupNote = currentDevice.BackupNote,

            AndroidId = RandomService.RandomAndroidId(),
            Baseband = baseband,
            BlueToothMacAddress = RandomService.GenerateMacAddress(),
            Board = board,
            Bootloader = RandomBootloader(baseband),
            Brand = brand,
            BuildDate = RandomBuildDate(buildDateUtc),
            BuildDateUtc = buildDateUtc.ToString(CultureInfo.InvariantCulture),
            BuildDescription = RandomBuildDescription(
                buildFlavor, release, buildId, buildIncremental
            ),
            BuildDisplayId = RandomBuildDisplayId(buildId, buildIncremental),
            BuildFlavor = buildFlavor,
            BuildHost = RandomBuildHost(),
            BuildId = buildId,
            BuildIncremental = buildIncremental,
            Code = code,
            Fingerprint = RandomFingerprint(
                brand, product, code, release, buildId, buildIncremental
            ),
            Gaid = RandomService.RandomGAID(),
            Gpu = gpu is null ? string.Empty : $"{gpu.GLVendor}|{gpu.GLRenderer}",
            GLVendor = gpu?.GLVendor ?? string.Empty,
            GLRenderer = gpu?.GLRenderer ?? string.Empty,
            Gsf = RandomService.RandomGSF(),
            Hardware = RandomHardware(brand, board),
            Imei = imei,
            Imei1 = imei1,
            Latitude = location?.Latitude ?? string.Empty,
            Longitude = location?.Longitude ?? string.Empty,
            Manufacturer = manufacturer,
            Model = model,
            Platform = RandomPlatform(board),
            Product = product,
            Release = release,
            SDK = sdk,
            SecurityPath = securityPath,
            SerialNo = RandomSerialNo(),
            WifiMacAddress = RandomService.GenerateWifiMacAddress(),
            Tags = "release-keys"
        };

        ApplyCarrier(result, carrier);
        return result;
    }

    public static string RandomBrand(DeviceModel currentDevice)
    {
        ArgumentNullException.ThrowIfNull(currentDevice);

        string[] candidates = ListBrand
            .Where(brand => !brand.Equals(
                currentDevice.Brand,
                StringComparison.OrdinalIgnoreCase
            ))
            .ToArray();

        if (candidates.Length == 0)
        {
            throw new InvalidOperationException("Không có brand khác thiết bị hiện tại.");
        }

        return candidates[Random.Shared.Next(candidates.Length)];
    }

    public static string RandomManufacturer(string brand)
    {
        int index = FindBrandIndex(brand);
        return ListManufacturer[index];
    }

    public static string RandomModel(string brand)
    {
        brand = NormalizeBrand(brand);

        return brand switch
        {
            "samsung" => $"SM-{RandomLetter()}{RandomDigits(3)}{RandomLetter()}",
            "xiaomi" => $"22{RandomDigits(5)}{RandomLetters(2)}",
            "oppo" => $"CPH{RandomDigits(4)}",
            "vivo" => $"V{RandomDigits(4)}",
            "google" => $"Pixel {Random.Shared.Next(5, 9)}" +
                (Random.Shared.Next(2) == 0 ? string.Empty : " Pro"),
            "oneplus" => Random.Shared.Next(2) == 0
                ? $"CPH{RandomDigits(4)}"
                : $"{new[] { "KB", "LE", "NE", "IN" }[Random.Shared.Next(4)]}{RandomDigits(4)}",
            _ => throw new ArgumentException("Brand không được hỗ trợ.", nameof(brand))
        };
    }

    public static string RandomBaseband(string brand, string model)
    {
        brand = NormalizeBrand(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        return brand switch
        {
            "samsung" => $"{model.Replace("SM-", string.Empty, StringComparison.OrdinalIgnoreCase)}" +
                $"{new[] { "XXU", "XXS", "DXU", "OLM" }[Random.Shared.Next(4)]}" +
                RandomAlphaNumeric(5),
            "xiaomi" =>
                $"V{new[] { "12.0.1.0", "12.5.1.0", "13.0.3.0", "14.0.2.0", "14.0.5.0" }[Random.Shared.Next(5)]}." +
                $"{"QRST"[Random.Shared.Next(4)]}{RandomAlphaNumeric(2)}" +
                new[] { "MIXM", "EUXM", "CNXM", "INXM" }[Random.Shared.Next(4)],
            "google" => model.Contains('6') || model.Contains('7') || model.Contains('8')
                ? $"{new[] { "g5123b", "g5300g" }[Random.Shared.Next(2)]}-" +
                    $"{Random.Shared.Next(100_000, 190_000)}-" +
                    $"{Random.Shared.Next(200_000, 290_000)}-B-" +
                    Random.Shared.Next(9_999_999)
                : $"g8150-00043-200409-B-{Random.Shared.Next(9_999_999)}",
            "oneplus" => RandomQualcommValue(),
            "oppo" or "vivo" => Random.Shared.Next(2) == 0
                ? RandomMediaTekValue()
                : RandomQualcommValue(),
            _ => throw new ArgumentException("Brand không được hỗ trợ.", nameof(brand))
        };

        static string RandomMediaTekValue() => Random.Shared.Next(2) == 0
            ? $"MOLY.LR12A.R2.MP.V{Random.Shared.Next(10, 100)}"
            : $"MOLY.LR13.R1.TC{Random.Shared.Next(9)}";

        static string RandomQualcommValue() => Random.Shared.Next(3) switch
        {
            0 => $"Q_V1_P14,Q_V1_P14_V1.{Random.Shared.Next(9_999)}",
            1 => $"MPSS.TA.2.3.c1-{Random.Shared.Next(99_999)}",
            _ => $"MPSS.HI.2.0.c5-{Random.Shared.Next(99_999)}"
        };
    }

    public static string RandomBoard() =>
        $"{RandomLetters(3).ToLowerInvariant()}{RandomDigits(4)}";

    public static string RandomBootloader(string baseband)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseband);
        return baseband;
    }

    public static long RandomBuildDateUtc(string securityPath)
    {
        if (!DateTimeOffset.TryParseExact(
            securityPath,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out DateTimeOffset patchDate
        ))
        {
            throw new ArgumentException(
                "SecurityPath phải có định dạng yyyy-MM-dd.",
                nameof(securityPath)
            );
        }

        return Random.Shared.NextInt64(
            patchDate.ToUnixTimeSeconds(),
            patchDate.AddMonths(6).ToUnixTimeSeconds()
        );
    }

    public static string RandomBuildDate(long buildDateUtc) => DateTimeOffset
        .FromUnixTimeSeconds(buildDateUtc)
        .UtcDateTime
        .ToString("ddd MMM dd HH:mm:ss 'UTC' yyyy", CultureInfo.InvariantCulture);

    public static string RandomBuildDescription(
        string buildFlavor,
        string release,
        string buildId,
        string buildIncremental
    ) => $"{buildFlavor} {release} {buildId} {buildIncremental} release-keys";

    public static string RandomBuildDisplayId(string buildId, string buildIncremental) =>
        $"{buildId}.{buildIncremental}";

    public static string RandomBuildFlavor(string product) => $"{product}-user";

    public static string RandomBuildHost() => $"{RandomLetters(4)}{RandomDigits(4)}";

    public static string RandomBuildId(long buildDateUtc) =>
        $"{RandomLetters(3)}{RandomDigits(1)}." +
        $"{DateTimeOffset.FromUnixTimeSeconds(buildDateUtc):yyMMdd}." +
        RandomDigits(3);

    public static string RandomBuildIncremental(string baseband)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseband);
        return baseband;
    }

    public static string RandomCode() =>
        $"{RandomLetters(Random.Shared.Next(5, 10)).ToLowerInvariant()}{RandomDigits(2)}";

    public static string RandomFingerprint(
        string brand,
        string product,
        string code,
        string release,
        string buildId,
        string buildIncremental
    ) => $"{brand}/{product}/{code}:{release}/{buildId}/{buildIncremental}:user/release-keys";

    public static string RandomHardware(string brand, string board) =>
        $"{brand}{board}".ToLowerInvariant();

    public static string RandomPlatform(string board)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(board);
        return board;
    }

    public static string RandomProduct(string code) =>
        $"{code}{RandomLetters(2).ToLowerInvariant()}";

    public static string RandomSdk() =>
        Random.Shared.Next(26, 36).ToString(CultureInfo.InvariantCulture);

    public static string RandomRelease(string sdk) => sdk switch
    {
        "26" => "8.0.0",
        "27" => "8.1.0",
        "28" => "9",
        "29" => "10",
        "30" => "11",
        "31" or "32" => "12",
        "33" => "13",
        "34" => "14",
        "35" => "15",
        _ => throw new ArgumentException("SDK không được hỗ trợ.", nameof(sdk))
    };

    public static string RandomSecurityPath(string sdk)
    {
        int releaseYear = sdk switch
        {
            "26" or "27" => 2017,
            "28" => 2018,
            "29" => 2019,
            "30" => 2020,
            "31" => 2021,
            "32" or "33" => 2022,
            "34" => 2023,
            "35" => 2024,
            _ => throw new ArgumentException("SDK không được hỗ trợ.", nameof(sdk))
        };

        DateTime start = new(releaseYear, 1, 1);
        int endYear = Math.Min(releaseYear + 2, DateTime.UtcNow.Year);
        int endMonth = endYear == DateTime.UtcNow.Year ? DateTime.UtcNow.Month : 12;
        DateTime end = new(endYear, endMonth, 1);
        DateTime date = start.AddDays(Random.Shared.Next((end - start).Days + 1));
        return date.ToString("yyyy-MM-01", CultureInfo.InvariantCulture);
    }

    public static string RandomSerialNo() => $"{RandomLetters(4)}{RandomDigits(8)}";

    private static void ApplyCarrier(DeviceModel device, SimCarrier? carrier)
    {
        if (carrier?.Attribute is null)
        {
            device.ICCID = string.Empty;
            device.IMSI = string.Empty;
            device.SimOperatorCountry = string.Empty;
            device.SimOperatorName = string.Empty;
            device.SimOperatorNumeric = string.Empty;
            device.SimPhoneNumber = string.Empty;
            return;
        }

        string mcc = carrier.Attribute.Mcc;
        string mnc = carrier.Attribute.Mnc;
        device.ICCID = RandomService.GenerateICCID(carrier.CountryCode);
        device.IMSI = RandomService.GenerateIMSI(mcc, mnc);
        device.SimOperatorCountry = carrier.CountryIso;
        device.SimOperatorName = carrier.Name;
        device.SimOperatorNumeric = mcc + mnc;
        device.SimPhoneNumber = RandomService.GeneratePhoneNumber(carrier);
        device.CountryCode = carrier.CountryIso;
    }

    private static SimCarrier? RandomCarrier()
    {
        List<SimCarrier> carriers = CarrierOptionService.GetCarriers()
            .Where(carrier => carrier.Attribute is not null)
            .ToList();
        return carriers.Count == 0 ? null : carriers[Random.Shared.Next(carriers.Count)];
    }

    private static Location? RandomLocation(string? countryIso)
    {
        List<Location> locations = LocationService.GetLocations();
        if (locations.Count == 0)
        {
            return null;
        }

        return LocationService.GetByCountry(countryIso ?? string.Empty, locations);
    }

    private static (string Imei, string Imei1) RandomImeis(string brand)
    {
        string imei = BrandIMEIService.RandomImeiFromBrand(brand);
        string imei1;
        do
        {
            imei1 = BrandIMEIService.RandomImeiFromBrand(brand);
        }
        while (imei1 == imei);

        return (imei, imei1);
    }

    private static string NormalizeBrand(string brand)
    {
        int index = FindBrandIndex(brand);
        return ListBrand[index];
    }

    private static int FindBrandIndex(string brand)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        int index = ListBrand
            .Select((value, index) => (value, index))
            .FirstOrDefault(item => item.value.Equals(
                brand.Trim(),
                StringComparison.OrdinalIgnoreCase
            ))
            .index;

        if (index < 0 || !ListBrand[index].Equals(brand.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Brand không tồn tại trong ListBrand.", nameof(brand));
        }

        return index;
    }

    private static char RandomLetter() => (char)('A' + Random.Shared.Next(26));

    private static string RandomLetters(int length) => new(
        Enumerable.Range(0, length).Select(_ => RandomLetter()).ToArray()
    );

    private static string RandomDigits(int length) => new(
        Enumerable.Range(0, length)
            .Select(_ => (char)('0' + Random.Shared.Next(10)))
            .ToArray()
    );

    private static string RandomAlphaNumeric(int length)
    {
        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(
            Enumerable.Range(0, length)
                .Select(_ => characters[Random.Shared.Next(characters.Length)])
                .ToArray()
        );
    }
}
