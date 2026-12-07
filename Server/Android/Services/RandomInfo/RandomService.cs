using System.Linq;
using System.Globalization;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Services.Files;
using System;
using System.Collections.Generic;

namespace H2.Server.Android.Services.RandomInfo;

public static class RandomService
{
    private const string HexCharacters = "0123456789ABCDEF";
    private const string AlphaNumericCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    private static readonly DeviceRandomConfig DeviceRandom =
        EmbeddedResourceService.ReadJson<DeviceRandomConfig>("RandomInfo/device_random.json");

    private static readonly WifiRandomConfig WifiRandom =
        EmbeddedResourceService.ReadJson<WifiRandomConfig>("RandomInfo/wifi_random.json");

    private static readonly UsernamesRandomConfig UsernamesRandom =
        EmbeddedResourceService.ReadJson<UsernamesRandomConfig>("RandomInfo/usernames_random.json");

    private static readonly PhoneNumberRandomConfig PhoneNumberRandom =
        EmbeddedResourceService.ReadJson<PhoneNumberRandomConfig>("RandomInfo/phone_number_random.json");

    public static readonly IReadOnlyList<string> ListBrand =
        DeviceRandom.Brands.Select(item => item.Brand).ToArray();

    public static readonly IReadOnlyList<string> ListManufacturer =
        DeviceRandom.Brands.Select(item => item.Manufacturer).ToArray();

    private static readonly IReadOnlyDictionary<string, string[]> BrandTacDictionary =
        DeviceRandom.Brands.ToDictionary(
            item => item.Brand,
            item => item.TacPrefixes,
            StringComparer.OrdinalIgnoreCase
        );

    private static readonly string[] SsidPrefixes = WifiRandom.SsidPrefixes;

    private static readonly string[] SsidSuffixes = WifiRandom.SsidSuffixes;

    private static readonly string[] WifiMacOuiPrefixes = WifiRandom.WifiMacOuiPrefixes;

    private static readonly IReadOnlyDictionary<string, string> HuaweiPlatformByCode =
        new Dictionary<string, string>(
            DeviceRandom.HuaweiPlatformByCode,
            StringComparer.OrdinalIgnoreCase
        );

    private static readonly string[] LastNames = UsernamesRandom.LastNames;

    private static readonly string[] MiddleNames = UsernamesRandom.MiddleNames;

    private static readonly string[] FirstNames = UsernamesRandom.FirstNames;

    private static readonly IReadOnlyDictionary<string, int> PhoneNumberLengths = BuildPhoneNumberLengths();

    #region Common and network identifiers

    public static int RandomInRange(int min, int max) => Random.Shared.Next(min, max);

    public static string GenerateSSID() => $"{Pick(SsidPrefixes)}{Pick(SsidSuffixes)}{(Random.Shared.Next(2) == 0 ? string.Empty : RandomInRange(10, 200))}";

    public static string RandomHexCharacters(int length = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        var characters = new char[length];
        for (var i = 0; i < characters.Length; i++)
        {
            characters[i] = HexCharacters[Random.Shared.Next(HexCharacters.Length)];
        }

        return new string(characters);
    }

    public static string GenerateBase64String()
    {
        string value;
        do
        {
            var bytes = new byte[16];
            Random.Shared.NextBytes(bytes);
            value = Convert.ToBase64String(bytes);
        }
        while (value.Contains('/') || value.Contains('+'));

        return value;
    }
    public static string RandomAndroidId() => RandomHex64Id();
    public static string RandomGAID() => Guid.NewGuid().ToString();
    public static string RandomGSF() => RandomHex64Id();

    public static string RandomHex64Id() => $"{Random.Shared.NextInt64(0, 1L << 32):x8}{Random.Shared.NextInt64(0, 1L << 32):x8}";

    public static string GenerateWifiMacAddress() => GenerateMacAddress(Pick(WifiMacOuiPrefixes), 3);

    public static string GenerateBSSID() => GenerateMacAddress(Pick(WifiMacOuiPrefixes), 3);

    public static string GeneratePhoneMacAddress() =>
        GenerateMacAddress(Pick(WifiMacOuiPrefixes), 3);

    public static string GenerateBluetoothMacAddress() => GenerateMacAddress(null, 6);

    #endregion

    #region SIM and device identifiers

    public static string GenerateIMSI(string MCC, string MNC)
    {
        ValidateNumericCode(MCC, 3, 3, nameof(MCC));
        ValidateNumericCode(MNC, 2, 3, nameof(MNC));

        int randomLength = 15 - MCC.Length - MNC.Length;
        return $"{MCC}{MNC}{RandomDigits(randomLength)}";
    }

    public static string GenerateICCID(string countryCode)
    {
        ValidateNumericCode(countryCode, 1, 3, nameof(countryCode));

        const int iccidLength = 20;
        string prefix = $"89{countryCode}01";
        string valueWithoutCheckDigit = prefix + RandomDigits(iccidLength - prefix.Length - 1);
        return valueWithoutCheckDigit + GenerateICCIDCheckSum(valueWithoutCheckDigit);
    }

    public static string GenerateEID(string countryCode)
    {
        ValidateNumericCode(countryCode, 1, 3, nameof(countryCode));

        const int eidLength = 32;
        string normalizedCountryCode = countryCode.PadLeft(3, '0');
        string prefix = $"89{normalizedCountryCode}";
        return prefix + RandomDigits(eidLength - prefix.Length);
    }

    public static string GeneratePhoneNumber(SimCarrier? simCarrier = null)
    {
        ArgumentNullException.ThrowIfNull(simCarrier);

        var value = $"+{simCarrier.CountryCode}{RandomDigits(18)}";
        var length = PhoneNumberLengths.TryGetValue(simCarrier.CountryName, out var configuredLength)
            ? configuredLength
            : simCarrier.CountryCode.Length + 11;

        return value[..length];
    }

    public static int RandomInRangeButExclude(int min, int max, int minExclude, int maxExclude)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(min, max);

        var excludedStart = Math.Max(min, minExclude);
        var excludedEnd = Math.Min(max, maxExclude == int.MaxValue ? int.MaxValue : maxExclude + 1);

        if (excludedStart >= excludedEnd)
        {
            return RandomInRange(min, max);
        }

        var availableCount = (long)excludedStart - min + max - excludedEnd;
        if (availableCount <= 0)
        {
            throw new ArgumentException("The excluded range covers every possible value.");
        }

        var offset = Random.Shared.NextInt64(availableCount);
        return offset < excludedStart - min ? (int)(min + offset) : (int)(excludedEnd + offset - (excludedStart - min));
    }

    public static string GenerateImei(string brand)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);

        string normalizedBrand = brand.Trim();
        if (!BrandTacDictionary.TryGetValue(normalizedBrand, out string[]? tacPrefixes) ||
            tacPrefixes.Length == 0)
        {
            throw new ArgumentException(
                $"Brand '{normalizedBrand}' không có TAC IMEI được cấu hình.",
                nameof(brand)
            );
        }

        string imeiWithoutCheckDigit = Pick(tacPrefixes) + RandomDigits(6);
        return imeiWithoutCheckDigit + CalculateLuhnCheckDigit(imeiWithoutCheckDigit);
    }

    public static (string Imei, string Imei1) GenerateImeiPair(string brand)
    {
        string imei = GenerateImei(brand);
        string imei1;

        do
        {
            imei1 = GenerateImei(brand);
        }
        while (imei1 == imei);

        return (imei, imei1);
    }


    #endregion

    #region Account data

    public static string GeneratePasswordText(string mode = "fullNameNumber", int minYear = 1990, int maxYear = 2005, int numberLength = 4)
    {
        mode = string.IsNullOrWhiteSpace(mode) ? "fullNameNumber" : mode;
        if (mode.Equals("randomAll", StringComparison.OrdinalIgnoreCase))
        {
            string[] modes =
            [
                "fullName",
                "fullNameYear",
                "fullNameNumber",
                "firstLast",
                "firstLastYear",
                "firstLastNumber",
                "firstMiddle",
                "firstMiddleYear",
                "firstMiddleNumber",
                "lastFirst",
                "lastFirstYear",
                "lastFirstNumber",
                "middleFirst",
                "middleFirstYear",
                "middleFirstNumber",
                "nameYear",
                "nameNumber"
            ];
            mode = modes[Random.Shared.Next(modes.Length)];
        }

        minYear = minYear <= 0 ? 1990 : minYear;
        maxYear = maxYear <= 0 ? 2005 : Math.Max(maxYear, minYear);
        numberLength = numberLength <= 0 ? 4 : numberLength;

        var lastName = Pick(LastNames);
        var middleName = Pick(MiddleNames);
        var firstName = Pick(FirstNames);
        var year = RandomInRange(minYear, maxYear + 1);
        var number = RandomDigits(numberLength);

        string result = mode switch
        {
            "fullName" => $"{lastName}{middleName}{firstName}",
            "fullNameYear" => $"{lastName}{middleName}{firstName}{year}",
            "firstLast" => $"{firstName}{lastName}",
            "firstLastYear" => $"{firstName}{lastName}{year}",
            "firstLastNumber" => $"{firstName}{lastName}{number}",
            "firstMiddle" => $"{firstName}{middleName}",
            "firstMiddleYear" => $"{firstName}{middleName}{year}",
            "firstMiddleNumber" => $"{firstName}{middleName}{number}",
            "lastFirst" => $"{lastName}{firstName}",
            "lastFirstYear" => $"{lastName}{firstName}{year}",
            "lastFirstNumber" => $"{lastName}{firstName}{number}",
            "middleFirst" => $"{middleName}{firstName}",
            "middleFirstYear" => $"{middleName}{firstName}{year}",
            "middleFirstNumber" => $"{middleName}{firstName}{number}",
            "nameYear" => $"{firstName}{year}",
            "nameNumber" => $"{firstName}{number}",
            _ => $"{lastName}{middleName}{firstName}{number}"
        };

        int targetLength = Random.Shared.Next(8, 13);
        if (result.Length < targetLength)
        {
            string padding = GeneratePasswordSuffix(targetLength - result.Length);
            bool endsWithYear = mode.EndsWith("Year", StringComparison.OrdinalIgnoreCase);
            bool endsWithNumber = mode.EndsWith("Number", StringComparison.OrdinalIgnoreCase);
            string trailingValue = endsWithYear ? year.ToString() : number;
            result = (endsWithYear || endsWithNumber) && Random.Shared.Next(2) == 0
                ? $"{result[..^trailingValue.Length]}{padding}{trailingValue}"
                : result + padding;
        }

        if (!result.Any(char.IsDigit))
        {
            int digitLength = Random.Shared.Next(1, Math.Min(4, result.Length) + 1);
            int digitIndex = Random.Shared.Next(result.Length - digitLength + 1);
            result = string.Concat(
                result.AsSpan(0, digitIndex),
                RandomDigits(digitLength),
                result.AsSpan(digitIndex + digitLength)
            );
        }

        return result;
    }

    public static string GenerateNote() => "null";

    public static string GenerateSafetyNet() => "a19,s910,s912";
    #endregion

    #region Android device and build data

    public static string RandomBrand(DeviceModel currentDevice)
    {
        ArgumentNullException.ThrowIfNull(currentDevice);
        string[] candidates = ListBrand
            .Where(brand => !brand.Equals(currentDevice.Brand, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return candidates.Length > 0
            ? Pick(candidates)
            : throw new InvalidOperationException("Không có brand khác thiết bị hiện tại.");
    }

    public static string NormalizeBrand(string brand)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        return ListBrand.FirstOrDefault(value => value.Equals(
            brand.Trim(), StringComparison.OrdinalIgnoreCase
        )) ?? throw new ArgumentException("Brand không tồn tại trong ListBrand.", nameof(brand));
    }

    public static string RandomManufacturer(string brand)
    {
        string normalizedBrand = NormalizeBrand(brand);
        int index = ListBrand
            .Select((value, index) => (value, index))
            .First(item => item.value == normalizedBrand)
            .index;
        return ListManufacturer[index];
    }

    public static string RandomModel(string brand)
    {
        return NormalizeBrand(brand) switch
        {
            "samsung" => $"SM-{RandomLetter()}{RandomDigits(3)}{RandomLetter()}",
            "xiaomi" => $"22{RandomDigits(5)}{RandomLetters(2)}",
            "oppo" => $"CPH{RandomDigits(4)}",
            "vivo" => $"V{RandomDigits(4)}",
            "google" => $"Pixel {Random.Shared.Next(5, 9)}" + (Random.Shared.Next(2) == 0 ? string.Empty : " Pro"),
            "oneplus" => Random.Shared.Next(2) == 0 ? $"CPH{RandomDigits(4)}" : $"{Pick(new[] { "KB", "LE", "NE", "IN" })}{RandomDigits(4)}",
            "realme" => $"RMX{RandomDigits(4)}",
            "huawei" => $"{Pick(new[] { "VOG", "ELE", "NOH", "ANA", "TAS", "JNY", "MAR", "STK" })}-{Pick(new[] { "L29", "AL00", "NX9", "LX1", "L09" })}",
            _ => throw new ArgumentException("Brand không được hỗ trợ.", nameof(brand))
        };
    }

    public static string RandomBaseband(
        string brand,
        string model,
        string board,
        string platform
    )
    {
        brand = NormalizeBrand(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(board);
        ArgumentException.ThrowIfNullOrWhiteSpace(platform);

        return brand switch
        {
            "samsung" => $"{model.Replace("SM-", string.Empty, StringComparison.OrdinalIgnoreCase)}" +
                $"{Pick(new[] { "XXU", "XXS", "DXU", "OLM", "U1", "S1", "BXX", "ZCU" })}{RandomAlphaNumeric(5)}",
            "xiaomi" => $"V{Pick(new[] { "12.0.1.0", "12.5.1.0", "13.0.3.0", "14.0.2.0", "14.0.5.0", "14.0.8.0", "15.0.2.0", "15.0.5.0" })}." +
                $"{"QRST"[Random.Shared.Next(4)]}{RandomAlphaNumeric(2)}" + Pick(new[] { "MIXM", "EUXM", "CNXM", "INXM", "IDXM", "RUXM", "TRXM", "TWXM" }),
            "google" => model.Contains('6') || model.Contains('7') || model.Contains('8')
                ? $"{Pick(new[] { "g5123b", "g5300g" })}-{Random.Shared.Next(100_000, 190_000)}-{Random.Shared.Next(200_000, 290_000)}-B-{Random.Shared.Next(9_999_999)}"
                : $"g8150-00043-200409-B-{Random.Shared.Next(9_999_999)}",
            "huawei" => Pick(new[] { "11C", "21C", "31C" }) + $"{RandomDigits(2)}B{RandomDigits(3)}S000C000",
            "oneplus" or "realme" or "oppo" or "vivo" =>
                platform.StartsWith("mt", StringComparison.OrdinalIgnoreCase)
                    ? RandomMediaTekBaseband()
                    : RandomQualcommBaseband(),
            _ => throw new ArgumentException("Brand không được hỗ trợ.", nameof(brand))
        };

        static string RandomMediaTekBaseband() => Random.Shared.Next(5) switch
        {
            0 => $"MOLY.LR12A.R2.MP.V{Random.Shared.Next(10, 100)}",
            1 => $"MOLY.LR13.R1.TC{Random.Shared.Next(10)}",
            2 => $"MOLY.LR12A.R3.MP.V{Random.Shared.Next(100, 200)}",
            3 => $"MOLY.NR15.R3.MP.V{Random.Shared.Next(10, 100)}",
            _ => $"MOLY.NR16.R3.MP.V{Random.Shared.Next(10, 100)}"
        };

        static string RandomQualcommBaseband() => Random.Shared.Next(6) switch
        {
            0 => $"Q_V1_P14,Q_V1_P14_V1.{Random.Shared.Next(9_999)}",
            1 => $"MPSS.TA.2.3.c1-{Random.Shared.Next(99_999)}",
            2 => $"MPSS.HI.2.0.c5-{Random.Shared.Next(99_999)}",
            3 => $"MPSS.AT.4.0.c2-{Random.Shared.Next(99_999)}",
            4 => $"MPSS.DE.4.0.1.c1-{Random.Shared.Next(99_999)}",
            _ => $"MPSS.HI.4.0.c8-{Random.Shared.Next(99_999)}"
        };
    }

    public static string GenerateRadioVersion(string brand, string model, string baseband)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseband);

        return NormalizeBrand(brand) switch
        {
            "samsung" => $"{model.Replace("SM-", string.Empty, StringComparison.OrdinalIgnoreCase)}" +
                $"{Pick(["XXU", "XXS", "BXX", "DXU"])}{Random.Shared.Next(1, 10)}{RandomAlphaNumeric(4)}",
            "google" => baseband,
            "xiaomi" => baseband,
            "huawei" => $"{baseband}-HISI-{RandomDigits(4)}",
            "oneplus" => $"{baseband}-OP-{RandomDigits(3)}",
            "oppo" => $"{baseband}-OPLUS-{RandomDigits(3)}",
            "realme" => $"{baseband}-RMX-{RandomDigits(3)}",
            "vivo" => $"{baseband}-BBK-{RandomDigits(3)}",
            _ => baseband
        };
    }

    public static string RandomBoard(string brand, string? code = null)
    {
        string normalizedBrand = NormalizeBrand(brand);

        if (normalizedBrand == "huawei")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(code);
            string normalizedCode = code.Trim().ToLowerInvariant();
            if (!HuaweiPlatformByCode.ContainsKey(normalizedCode))
            {
                throw new ArgumentException("Huawei code không có platform được cấu hình.", nameof(code));
            }

            return $"hw{normalizedCode}";
        }

        return normalizedBrand switch
        {
            "samsung" => Pick(["exynos7880", "exynos9820", "exynos990", "exynos2100", "exynos2200", "universal9611", "lahaina", "taro", "kalama"]),
            "xiaomi" => Pick(["sdm845", "sm7150", "sm7250", "sm8250", "sm8350", "sm8450", "sm8550", "alioth", "munch", "taro"]),
            "google" => Pick(["redfin", "oriole", "raven", "bluejay", "panther", "cheetah", "lynx", "shiba", "husky", "akita"]),
            "oneplus" => Pick(["msm8998", "kona", "lahaina", "taro", "kalama", "pineapple", "mt6893", "mt6983"]),
            "oppo" => Pick(["mt6779v", "mt6853", "mt6877", "mt6889", "mt6893", "mt6983", "sm7250", "sm8250", "sm8350", "sm8550"]),
            "vivo" => Pick(["mt6853", "mt6877", "mt6893", "mt6983", "sm7250", "sm8250", "sm8350", "sm8550"]),
            "realme" => Pick(["mt6853", "mt6877", "mt6889", "sm7250", "sm8250", "sm8350", "sm8450", "sm8550"]),
            _ => $"msm{RandomDigits(4)}"
        };
    }
    public static string RandomBootloader(
        string brand,
        string model,
        string code,
        string board
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(board);

        return NormalizeBrand(brand) switch
        {
            "samsung" => $"{model.Replace("SM-", string.Empty, StringComparison.OrdinalIgnoreCase)}" +
                $"{Pick(["XXU", "XXS", "U", "S"])}{Random.Shared.Next(1, 10)}{RandomAlphaNumeric(4)}",
            "xiaomi" => $"{code}-{board}-{RandomAlphaNumeric(8).ToLowerInvariant()}",
            "google" => $"{code}-{board}-{RandomDigits(6)}-{RandomDigits(6)}",
            "huawei" => $"{model.Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase)}" +
                $"-{code.ToUpperInvariant()}-{board.ToUpperInvariant()}-C{RandomDigits(3)}",
            "oneplus" => $"{code}-{board}-{RandomAlphaNumeric(8).ToLowerInvariant()}",
            "oppo" => $"{model}-{code}-{board}-{RandomAlphaNumeric(6)}",
            "vivo" => $"{model}-{code}-{board}-{RandomAlphaNumeric(6)}",
            "realme" => $"{model}-{code}-{board}-{RandomAlphaNumeric(6)}",
            _ => $"{code}-{board}-{RandomAlphaNumeric(8)}"
        };
    }

    public static long RandomBuildDateUtc(string securityPath)
    {
        if (!DateTimeOffset.TryParseExact(
            securityPath, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out DateTimeOffset patchDate
        ))
        {
            throw new ArgumentException(
                "SecurityPath phải có định dạng yyyy-MM-dd.", nameof(securityPath)
            );
        }

        int chance = Random.Shared.Next(100);
        int offsetDays = chance switch
        {
            < 70 => Random.Shared.Next(-15, 31),
            < 95 => Random.Shared.Next(31, 91),
            _ => Random.Shared.Next(91, 181)
        };

        DateTimeOffset buildDate = patchDate
            .AddDays(offsetDays)
            .AddHours(Random.Shared.Next(24))
            .AddMinutes(Random.Shared.Next(60))
            .AddSeconds(Random.Shared.Next(60));

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (buildDate > now)
        {
            DateTimeOffset earliest = now.AddDays(-Random.Shared.Next(1, 31));
            long availableSeconds = Math.Max(
                1,
                (long)(now - earliest).TotalSeconds
            );

            buildDate = earliest.AddSeconds(
                Random.Shared.NextInt64(availableSeconds)
            );
        }

        return buildDate.ToUnixTimeSeconds();
    }

    public static string RandomBuildDate(long buildDateUtc) => DateTimeOffset
        .FromUnixTimeSeconds(buildDateUtc).UtcDateTime
        .ToString("ddd MMM dd HH:mm:ss 'UTC' yyyy", CultureInfo.InvariantCulture);

    public static string RandomBuildDescription(
        string buildFlavor, string release, string buildId, string buildIncremental
    ) => $"{buildFlavor} {release} {buildId} {buildIncremental} release-keys";

    public static string RandomBuildDisplayId(string buildId, string buildIncremental) =>
        $"{buildId}.{buildIncremental}";

    public static string RandomBuildFlavor(string product) => $"{product}-user";
    public static string GenerateSerialNo() => RandomHexCharacters(16).ToLowerInvariant();
    public static string RandomBuildHost(string brand)
    {
        return NormalizeBrand(brand) switch
        {
            "samsung" => Pick(["SWD", "21DH", "23DK", "SEH", "R58M"]) + $"{RandomLetter()}{RandomDigits(4)}",
            "xiaomi" => Pick(["xiaomi.eu", "miui-ota", "c3-miui", "builder-miui", "release-miui"]) + $"-{RandomAlphaNumeric(3).ToLowerInvariant()}",
            "google" => Pick(["abfarm", "cbfarm", "dbfarm", "rbe-ab", "gcp-prod"]) + $"-{RandomDigits(3)}",
            "oneplus" => Pick(["ubuntu", "op-build", "hyd-builder", "release-host"]) + $"-{RandomDigits(2)}",
            "oppo" => Pick(["oppo-build", "oplus-rd", "release-host", "ota-builder"]) + $"-{RandomDigits(2)}",
            "vivo" => Pick(["vivo-build", "bbk-rd", "compiler", "release-host"]) + $"-{RandomDigits(2)}",
            "realme" => Pick(["rmx-build", "realme-rd", "compile-host"]) + $"-{RandomDigits(2)}",
            "huawei" => Pick(["shrd-build", "sz-builder", "bj-compile", "wbg-build"]) + $"-{RandomDigits(2)}",
            _ => $"{RandomLetters(4).ToLowerInvariant()}-{RandomDigits(2)}"
        };
    }

    public static string RandomBuildId(long buildDateUtc) =>
        $"{RandomLetters(3)}{RandomDigits(1)}." +
        $"{DateTimeOffset.FromUnixTimeSeconds(buildDateUtc):yyMMdd}.{RandomDigits(3)}";

    public static string RandomBuildIncremental(
        string brand,
        long buildDateUtc
    )
    {
        DateTimeOffset buildDate = DateTimeOffset.FromUnixTimeSeconds(buildDateUtc);

        return NormalizeBrand(brand) switch
        {
            "samsung" => RandomDigits(9),
            "xiaomi" => $"V{buildDate:yyMMdd}.{RandomDigits(3)}",
            "google" => $"{buildDate:yyMMdd}.{RandomDigits(3)}",
            "huawei" => $"C{RandomDigits(3)}E{RandomDigits(2)}R{RandomDigits(2)}P{RandomDigits(2)}",
            "oneplus" => $"{buildDate:yyMMdd}{RandomDigits(4)}",
            "oppo" => $"{buildDate:yyyyMMdd}{RandomDigits(3)}",
            "vivo" => $"{buildDate:yyyyMMdd}.{RandomDigits(2)}",
            "realme" => $"{buildDate:yyyyMMdd}{RandomDigits(3)}",
            _ => $"{buildDate:yyyyMMdd}{RandomDigits(4)}"
        };
    }


    public static string RandomCode(string brand)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);

        return NormalizeBrand(brand) switch
        {
            "samsung" => Pick(["p3s", "c2s", "a5y17lte", "beyond1", "crownlte", "star1lte", "o1s", "t2s", "d2s", "r8q", "dm1q", "dm2q", "b0q", "a54x", "m54x"]),
            "xiaomi" => Pick(["dipper", "alioth", "munch", "taoyao", "tucana", "zeus", "cupid", "psyche", "venus", "star", "marble", "fuxi", "ishtar", "garnet", "duchamp"]),
            "google" => Pick(["redfin", "oriole", "raven", "bluejay", "panther", "cheetah", "lynx", "shiba", "husky", "akita"]),
            "oneplus" => Pick(["kebab", "lemonade", "martini", "hotdog", "guacamole", "salami", "waffle", "aston", "avicii", "nord"]),
            "oppo" => Pick(["penn", "kunlun", "wly", "sala", "cph2025", "cph2173", "ossi", "kasi", "holi", "ivan"]),
            "vivo" => Pick(["pd2049", "pd2186", "pd2227", "v2130a", "v2050a", "pd2243", "pd2303", "pd2324", "v2246", "v2312"]),
            "realme" => Pick(["martian", "racer", "salami", "bitra", "dart", "flash", "obiwan", "monet"]),
            "huawei" => Pick(["vog", "ele", "noh", "ana", "tas", "jny", "mar", "stk", "wal", "alp"]),
            _ => $"{RandomLetters(5).ToLowerInvariant()}{RandomDigits(2)}"
        };
    }

    public static string RandomProduct(string brand, string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        return NormalizeBrand(brand) switch
        {
            "samsung" => $"{code}xx",
            "xiaomi" or "google" or "oneplus" or "oppo" or "vivo" or "realme" or "huawei" => code,
            _ => code
        };
    }
    public static string RandomFingerprint(
        string brand, string product, string code, string release,
        string buildId, string buildIncremental
    ) => $"{brand}/{product}/{code}:{release}/{buildId}/{buildIncremental}:user/release-keys";

    public static string RandomHardware(string brand, string board)
    {
        string normalizedBrand = NormalizeBrand(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(board);
        var lowerBoard = board.ToLowerInvariant();

        if (normalizedBrand == "huawei")
        {
            return GetHuaweiPlatformFromBoard(lowerBoard);
        }

        if (lowerBoard == "redfin" ||
            lowerBoard.StartsWith("sm") || lowerBoard.StartsWith("sdm") || lowerBoard.StartsWith("msm") ||
            new[] { "kona", "lahaina", "taro", "kalama", "pineapple", "alioth", "munch" }.Contains(lowerBoard))
        {
            return "qcom";
        }

        if (new[] { "oriole", "raven", "bluejay", "panther", "cheetah", "lynx", "shiba", "husky", "akita" }.Contains(lowerBoard))
        {
            return lowerBoard switch
            {
                "oriole" or "raven" or "bluejay" => "gs101",
                "panther" or "cheetah" or "lynx" => "gs201",
                _ => "gs301"
            };
        }

        if (lowerBoard == "exynos7880") return "samsungexynos7880";

        return board;
    }

    public static string RandomPlatform(string brand, string board)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(board);

        var lowerBoard = board.ToLowerInvariant();

        return NormalizeBrand(brand) switch
        {
            "samsung" => lowerBoard.StartsWith("exynos")
                ? lowerBoard.Replace("exynos", "universal", StringComparison.OrdinalIgnoreCase)
                : lowerBoard,

            "google" => lowerBoard switch
            {
                "redfin" => "sm7250",
                "bluejay" => "gs101",
                "raven" or "oriole" => "gs101",
                "panther" or "cheetah" or "lynx" => "gs201",
                "shiba" or "husky" or "akita" => "gs301",
                _ => "msm8998"
            },

            "xiaomi" => lowerBoard switch
            {
                "alioth" => "sm8250",
                "dipper" => "sdm845",
                "munch" => "sm8250",
                "taro" => "sm8450",
                _ => lowerBoard
            },

            "oneplus" or "oppo" or "vivo" or "realme" => lowerBoard switch
            {
                "kona" => "sm8250",
                "lahaina" => "sm8350",
                "taro" => "sm8450",
                "kalama" => "sm8550",
                "pineapple" => "sm8650",
                _ => lowerBoard
            },

            "huawei" => GetHuaweiPlatformFromBoard(lowerBoard),
            _ => lowerBoard
        };
    }

    public static string GetSocManufacturer(string platform, string fallbackManufacturer)
    {
        if (string.IsNullOrWhiteSpace(platform)) return fallbackManufacturer;

        string value = platform.Trim().ToLowerInvariant();
        if (value.StartsWith("mt") || value.Contains("mediatek")) return "MediaTek";
        if (value.StartsWith("sm") || value.StartsWith("sdm") ||
            value.StartsWith("msm") || value.StartsWith("qcom") ||
            value is "kona" or "lahaina" or "taro" or "kalama" or "pineapple")
            return "Qualcomm";
        if (value.StartsWith("exynos") || value.StartsWith("samsungexynos") ||
            value.StartsWith("universal"))
            return "Samsung";
        if (value.StartsWith("gs")) return "Google";
        if (value.StartsWith("kirin") || value.StartsWith("hi")) return "HiSilicon";

        return fallbackManufacturer;
    }

    private static string GetHuaweiPlatformFromBoard(string board)
    {
        string code = board.StartsWith("hw", StringComparison.OrdinalIgnoreCase)
            ? board[2..]
            : board;

        return HuaweiPlatformByCode.TryGetValue(code, out string? platform)
            ? platform
            : throw new ArgumentException("Huawei board không có platform được cấu hình.", nameof(board));
    }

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

    public static void NormalizeBuildDate(DeviceModel device)
    {
        ArgumentNullException.ThrowIfNull(device);

        device.BuildDateUtc = device.BuildDateUtc?.Trim() ?? string.Empty;
        device.BuildDate = device.BuildDate?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(device.BuildDateUtc))
        {
            return;
        }

        device.BuildDateUtc = device.BuildDateUtc.Length switch
        {
            > 10 => device.BuildDateUtc[..10],
            < 10 => device.BuildDateUtc.PadRight(10, '0'),
            _ => device.BuildDateUtc
        };

        if (
            string.IsNullOrEmpty(device.BuildDate) &&
            long.TryParse(device.BuildDateUtc, out long buildDateUtc)
        )
        {
            device.BuildDate = DateTimeOffset
                .FromUnixTimeSeconds(buildDateUtc)
                .UtcDateTime
                .ToString("ddd MMM dd HH:mm:ss 'UTC' yyyy", CultureInfo.InvariantCulture);
        }
    }

    #endregion

    #region Internal helpers

    private static T Pick<T>(IReadOnlyList<T> values) => values[Random.Shared.Next(values.Count)];

    private static char RandomLetter() => (char)('A' + Random.Shared.Next(26));

    private static string RandomLetters(int length) => new(
        Enumerable.Range(0, length).Select(_ => RandomLetter()).ToArray()
    );

    private static string RandomAlphaNumeric(int length)
    {
        return new string(
            Enumerable.Range(0, length)
                .Select(_ => AlphaNumericCharacters[Random.Shared.Next(AlphaNumericCharacters.Length)]).ToArray()
        );
    }

    private static string GeneratePasswordSuffix(int length)
    {
        if (length <= 0)
        {
            return string.Empty;
        }

        return Random.Shared.Next(3) switch
        {
            0 => RandomDigits(length),
            1 => RandomLetters(length).ToLowerInvariant(),
            _ when length == 1 => Random.Shared.Next(2) == 0
                ? RandomDigits(1)
                : RandomLetters(1).ToLowerInvariant(),
            _ => GenerateMixedPasswordSuffix(length)
        };
    }

    private static string GenerateMixedPasswordSuffix(int length)
    {
        int letterCount = Random.Shared.Next(1, length);
        string letters = RandomLetters(letterCount).ToLowerInvariant();
        string digits = RandomDigits(length - letterCount);

        return Random.Shared.Next(2) == 0
            ? letters + digits
            : digits + letters;
    }

    private static string RandomDigits(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        var digits = new char[length];
        for (var i = 0; i < digits.Length; i++)
        {
            digits[i] = (char)('0' + Random.Shared.Next(10));
        }

        return new string(digits);
    }

    private static string GenerateMacAddress(string? prefix, int randomOctetCount)
    {
        var octets = new string[randomOctetCount + (prefix is null ? 0 : 3)];
        var offset = 0;

        if (prefix is not null)
        {
            prefix.Split(':').CopyTo(octets, 0);
            offset = 3;
        }

        for (var i = offset; i < octets.Length; i++)
        {
            octets[i] = Random.Shared.Next(256).ToString("x2");
        }

        return string.Join(':', octets);
    }

    private static int GenerateICCIDCheckSum(string value) =>
        CalculateLuhnCheckDigit(value);

    private static int CalculateLuhnCheckDigit(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var sum = 0;
        var shouldDouble = true;

        for (var i = value.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(value[i]))
            {
                throw new ArgumentException("Value must contain digits only.", nameof(value));
            }

            var digit = value[i] - '0';
            if (shouldDouble)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            shouldDouble = !shouldDouble;
        }

        return (10 - sum % 10) % 10;
    }

    private static void ValidateNumericCode(
        string value,
        int minLength,
        int maxLength,
        string parameterName
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);

        if (value.Length < minLength || value.Length > maxLength || value.Any(character => !char.IsDigit(character)))
        {
            string expectedLength = minLength == maxLength
                ? $"exactly {minLength}"
                : $"between {minLength} and {maxLength}";
            throw new ArgumentException(
                $"Value must contain {expectedLength} digits.",
                parameterName
            );
        }
    }

    private static IReadOnlyDictionary<string, int> BuildPhoneNumberLengths()
    {
        var lengths = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (PhoneNumberLengthGroupConfig group in PhoneNumberRandom.PhoneNumberLengthGroups)
        {
            foreach (string country in group.Countries)
            {
                lengths[country] = group.Length;
            }
        }

        return lengths;
    }

    #endregion
}
