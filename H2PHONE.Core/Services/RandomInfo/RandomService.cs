using System.Linq;
using System.Globalization;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Models.RandomInfo;
using System;
using System.Collections.Generic;

namespace H2PHONE.Core.Services.RandomInfo;

public static class RandomService
{
    private const string HexCharacters = "0123456789ABCDEF";

    public static readonly IReadOnlyList<string> ListBrand =
    ["samsung", "xiaomi", "oppo", "vivo", "google", "oneplus"];

    public static readonly IReadOnlyList<string> ListManufacturer =
    ["samsung", "Xiaomi", "OPPO", "vivo", "Google", "OnePlus"];

    private static readonly string[] SsidPrefixes =
    [
        "Tecenco152", "BuffalloAKA", "CISCO_KOA", "Tenda_5GHZ", "FAST_JC_AK",
        "Qualcom_AKC", "Aruba_BOC", "MICRO_JSC", "Tenda_JKX", "", "DrayTek_JKK",
        "TOTOLINK_MOX", "TECHI_AIDA", "CISCO_57A", "Cambium_JUI", "Fortinet_10A", "Ubiquiti_MOX"
    ];

    private static readonly string[] SsidSuffixes =
    ["_MCA", "_X1", "X2", "_Tollouse", "_MiA", "_Snap", "_JNEY", "_KAM", "_MCK", "", "_LCU", "_AKO", "", "_JUO"];

    private static readonly string[] WifiMacOuiPrefixes =
    ["38:e6:0a", "48:2c:a0", "50:8f:4c", "7c:03:5e", "50:a0:09", "64:09:80", "74:23:44", "b4:3a:28", "80:18:a7", "88:83:a2", "c8:19:f7"];

    private static readonly string[] RadioVersions =
    ["J410FXXS2ATF1", "A260FJVU6ATF1", "G610FDDS1CTE2", "J610GUBS4BTF2", "A260GDDS7ATH2", "J701FXXU6BRI2", "G935FXXS8ETC2", "J260MUBU4ASF1", "A307FNXXU1ASI1", "A015MUBU1ASLC"];

    private static readonly string[] RadioVersionSuffixes = ["X", "Y", "Z", "T", "W"];
    private static readonly string[] DefaultImeiTacPrefixes = ["35584011", "35249411"];
    private static readonly string[] LastNames = ["nguyen", "tran", "le", "pham", "hoang", "huynh", "phan", "vu", "vo", "dang", "bui", "do"];
    private static readonly string[] MiddleNames = ["van", "duc", "minh", "quang", "hoang", "gia", "thanh", "tuan", "anh", "huu"];
    private static readonly string[] FirstNames = ["an", "bao", "huy", "khang", "long", "nam", "phong", "quan", "son", "dat", "hai", "duy"];

    private static readonly IReadOnlyDictionary<string, int> PhoneNumberLengths = BuildPhoneNumberLengths();

    public static int RandomInRange(int min, int max) => Random.Shared.Next(min, max);

    public static string GenerateSSID() => $"{Pick(SsidPrefixes)}{Pick(SsidSuffixes)}{RandomInRange(10, 200)}";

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

    public static string GenerateRadioVersion() => $"{Pick(RadioVersions)}{Pick(RadioVersionSuffixes)}";

    public static string GenerateIMSI(string MCC, string MNC)
    {
        ArgumentException.ThrowIfNullOrEmpty(MCC);
        ArgumentException.ThrowIfNullOrEmpty(MNC);

        var randomLength = MCC.Length + MNC.Length == 6 ? 9 : 10;
        return $"{MCC}{MNC}{RandomDigits(randomLength)}";
    }

    public static string GenerateICCID(string countryCode)
    {
        ArgumentException.ThrowIfNullOrEmpty(countryCode);

        var value = $"89{countryCode}01{RandomDigits(12)}";
        return value + GenerateICCIDCheckSum(value);
    }

    public static string GenerateEID(string countryCode)
    {
        ArgumentException.ThrowIfNullOrEmpty(countryCode);

        var value = $"89{countryCode}01{RandomDigits(12)}";
        var eid = value + GenerateICCIDCheckSum(value);
        return eid + RandomDigits(32 - eid.Length);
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

    public static string RandomImei(string begin = "")
    {
        string value = string.IsNullOrEmpty(begin) ? Pick(DefaultImeiTacPrefixes) : begin;
        value += RandomDigits(Math.Max(0, 14 - value.Length));
        return value + LuhnCheckDigit(value);
    }

    public static string GeneratePasswordText(string mode = "fullNameNumber", int minYear = 1990, int maxYear = 2005, int numberLength = 4)
    {
        mode = string.IsNullOrWhiteSpace(mode) ? "fullNameNumber" : mode;
        minYear = minYear <= 0 ? 1990 : minYear;
        maxYear = maxYear <= 0 ? 2005 : Math.Max(maxYear, minYear);
        numberLength = numberLength <= 0 ? 4 : numberLength;

        var lastName = Pick(LastNames);
        var middleName = Pick(MiddleNames);
        var firstName = Pick(FirstNames);
        var year = RandomInRange(minYear, maxYear + 1);
        var number = RandomDigits(numberLength);

        return mode switch
        {
            "fullNameYear" => $"{lastName}{middleName}{firstName}{year}",
            "nameNumber" => $"{firstName}{number}",
            _ => $"{lastName}{middleName}{firstName}{number}"
        };
    }

public static string GenerateCustomNote() => "null";
    
    public static string GenerateSafetyNet() => "a19,s910,s912";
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
            "google" => $"Pixel {Random.Shared.Next(5, 9)}" +
                (Random.Shared.Next(2) == 0 ? string.Empty : " Pro"),
            "oneplus" => Random.Shared.Next(2) == 0
                ? $"CPH{RandomDigits(4)}"
                : $"{Pick(new[] { "KB", "LE", "NE", "IN" })}{RandomDigits(4)}",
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
                $"{Pick(new[] { "XXU", "XXS", "DXU", "OLM" })}{RandomAlphaNumeric(5)}",
            "xiaomi" => $"V{Pick(new[] { "12.0.1.0", "12.5.1.0", "13.0.3.0", "14.0.2.0", "14.0.5.0" })}." +
                $"{"QRST"[Random.Shared.Next(4)]}{RandomAlphaNumeric(2)}" +
                Pick(new[] { "MIXM", "EUXM", "CNXM", "INXM" }),
            "google" => model.Contains('6') || model.Contains('7') || model.Contains('8')
                ? $"{Pick(new[] { "g5123b", "g5300g" })}-{Random.Shared.Next(100_000, 190_000)}-" +
                    $"{Random.Shared.Next(200_000, 290_000)}-B-{Random.Shared.Next(9_999_999)}"
                : $"g8150-00043-200409-B-{Random.Shared.Next(9_999_999)}",
            "oneplus" => RandomQualcommBaseband(),
            "oppo" or "vivo" => Random.Shared.Next(2) == 0
                ? RandomMediaTekBaseband()
                : RandomQualcommBaseband(),
            _ => throw new ArgumentException("Brand không được hỗ trợ.", nameof(brand))
        };

        static string RandomMediaTekBaseband() => Random.Shared.Next(2) == 0
            ? $"MOLY.LR12A.R2.MP.V{Random.Shared.Next(10, 100)}"
            : $"MOLY.LR13.R1.TC{Random.Shared.Next(9)}";

        static string RandomQualcommBaseband() => Random.Shared.Next(3) switch
        {
            0 => $"Q_V1_P14,Q_V1_P14_V1.{Random.Shared.Next(9_999)}",
            1 => $"MPSS.TA.2.3.c1-{Random.Shared.Next(99_999)}",
            _ => $"MPSS.HI.2.0.c5-{Random.Shared.Next(99_999)}"
        };
    }

   public static string RandomBoard(string brand)
    {
        return NormalizeBrand(brand) switch
        {
            "samsung" => Pick(["exynos2100", "exynos990", "exynos7880", "taro", "lahaina", "universal9815"]),
            "xiaomi"  => Pick(["sdm845", "sm8250", "sm8350", "alioth", "taro", "msm8998"]),
            "google"  => Pick(["redfin", "raven", "panther", "cheetah", "shiba", "husky"]),
            "oneplus" => Pick(["kona", "lahaina", "taro", "kalama", "msm8998"]),
            "oppo"    => Pick(["mt6889", "mt6893", "sm8350", "sm8250", "mt6779v"]),
            "vivo"    => Pick(["mt6853", "mt6877", "sm8250", "sm8350"]),
            _         => $"msm{RandomDigits(4)}"
        };
    }
    public static string RandomBootloader(string baseband)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseband);
        return baseband;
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

        return Random.Shared.NextInt64(
            patchDate.ToUnixTimeSeconds(), patchDate.AddMonths(6).ToUnixTimeSeconds()
        );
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
            "samsung" => $"SWD{RandomLetter()}{RandomDigits(4)}", // VD: SWDH4176
            "xiaomi"  => Pick(["xiaomi.eu", "miui-ota-bd1", "c4b12"]),
            "google"  => Pick(["abfarm", "cbfarm", "dbfarm"]) + $"-{RandomDigits(3)}",
            _         => $"{RandomLetters(4).ToLowerInvariant()}-{RandomDigits(2)}"
        };
    }

    public static string RandomBuildId(long buildDateUtc) =>
        $"{RandomLetters(3)}{RandomDigits(1)}." +
        $"{DateTimeOffset.FromUnixTimeSeconds(buildDateUtc):yyMMdd}.{RandomDigits(3)}";

    public static string RandomBuildIncremental(string baseband)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseband);
        return baseband;
    }

    public static string RandomCode(string brand)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);

        return NormalizeBrand(brand) switch
        {
            "samsung" => Pick(new[] { "p3s", "c2s", "a5y17lte", "beyond1", "crownlte", "star1lte", "o1s", "t2s", "d2s", "r8q" }),
            "xiaomi"  => Pick(new[] { "dipper", "alioth", "munch", "taoyao", "tucana", "zeus", "cupid", "psyche", "venus", "star" }),
            "google"  => Pick(new[] { "redfin", "raven", "panther", "cheetah", "shiba", "husky", "oriole", "bluejay" }),
            "oneplus" => Pick(new[] { "kebab", "lemonade", "martini", "hotdog", "guacamole", "salami" }),
            "oppo"    => Pick(new[] { "penn", "kunlun", "wly", "sala", "cph2025", "cph2173" }),
            "vivo"    => Pick(new[] { "pd2049", "pd2186", "pd2227", "v2130a", "v2050a", "pd2243" }),
            _         => $"{RandomLetters(5).ToLowerInvariant()}{RandomDigits(2)}"
        };
    }

    public static string RandomProduct(string brand, string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        return NormalizeBrand(brand) switch
        {
            "samsung" => $"{code}xx",  
            "xiaomi"  => code,        
            "google"  => code,
            "oneplus" => code,
            "oppo"    => code,
            "vivo"    => code,
            _         => code
        };
    }
    public static string RandomFingerprint(
        string brand, string product, string code, string release,
        string buildId, string buildIncremental
    ) => $"{brand}/{product}/{code}:{release}/{buildId}/{buildIncremental}:user/release-keys";

public static string RandomHardware(string brand, string board)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(board);
        var lowerBoard = board.ToLowerInvariant();

        // Nếu mã board thuộc dòng Qualcomm -> hardware luôn là "qcom"
        if (lowerBoard.StartsWith("sm") || lowerBoard.StartsWith("sdm") || lowerBoard.StartsWith("msm") || 
            new[] { "kona", "lahaina", "taro", "kalama", "alioth" }.Contains(lowerBoard))
        {
            return "qcom";
        }

        // Nếu là dòng Google Pixel (Chip Tensor) -> hardware là gs...
        if (new[] { "raven", "panther", "cheetah", "shiba", "husky" }.Contains(lowerBoard))
        {
            return Pick(["gs101", "gs201", "gs301"]);
        }

        // Exynos cũ của Samsung có tiền tố "samsungexynos"
        if (lowerBoard == "exynos7880") return "samsungexynos7880";

        // Mặc định (MTK, Exynos đời mới) -> hardware trùng với board
        return board;
    }

public static string RandomPlatform(string brand, string board)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(brand);
        ArgumentException.ThrowIfNullOrWhiteSpace(board);

        var lowerBoard = board.ToLowerInvariant();

        return NormalizeBrand(brand) switch
        {
            // Samsung: Đổi "exynos" thành "universal", các chip khác (Snapdragon) giữ nguyên
            "samsung" => lowerBoard.StartsWith("exynos") 
                ? lowerBoard.Replace("exynos", "universal", StringComparison.OrdinalIgnoreCase) 
                : lowerBoard,

            // Google: Map tên mã nội bộ sang mã chip thực tế (Tensor hoặc Snapdragon)
            "google" => lowerBoard switch
            {
                "redfin" => "sm7250",                 // Pixel 5
                "raven" or "oriole" => "gs101",       // Pixel 6 / 6 Pro (Tensor G1)
                "panther" or "cheetah" => "gs201",    // Pixel 7 / 7 Pro (Tensor G2)
                "shiba" or "husky" => "gs301",        // Pixel 8 / 8 Pro (Tensor G3)
                _ => "msm8998"
            },

            // Xiaomi: Nếu board là tên mã máy, trả về mã chip tương ứng. Nếu không, giữ nguyên.
            "xiaomi" => lowerBoard switch
            {
                "alioth" => "sm8250",                 // Poco F3 / Redmi K40
                "dipper" => "sdm845",                 // Mi 8
                "munch" => "sm8250",                  // Redmi K40S
                _ => lowerBoard
            },

            // OnePlus, OPPO, vivo: Thường dùng trực tiếp mã MediaTek (mt...) hoặc Qualcomm (sm... / kona / taro)
            "oneplus" or "oppo" or "vivo" => lowerBoard switch
            {
                // Phòng trường hợp board bạn random ra dạng CPH... hoặc PD... thì quy đổi về chip
                "cph2025" or "pd2049" => "sm8250",
                _ => lowerBoard
            },

            // Mặc định an toàn
            _ => lowerBoard
        };
    }


    public static string RandomSdk() =>
        Random.Shared.Next(26, 36).ToString(CultureInfo.InvariantCulture);

    public static string RandomRelease(string sdk) => sdk switch
    {
        "26" => "8.0.0", "27" => "8.1.0", "28" => "9", "29" => "10",
        "30" => "11", "31" or "32" => "12", "33" => "13", "34" => "14",
        "35" => "15",
        _ => throw new ArgumentException("SDK không được hỗ trợ.", nameof(sdk))
    };

    public static string RandomSecurityPath(string sdk)
    {
        int releaseYear = sdk switch
        {
            "26" or "27" => 2017, "28" => 2018, "29" => 2019, "30" => 2020,
            "31" => 2021, "32" or "33" => 2022, "34" => 2023, "35" => 2024,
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

    private static T Pick<T>(IReadOnlyList<T> values) => values[Random.Shared.Next(values.Count)];

    private static char RandomLetter() => (char)('A' + Random.Shared.Next(26));

    private static string RandomLetters(int length) => new(
        Enumerable.Range(0, length).Select(_ => RandomLetter()).ToArray()
    );

    private static string RandomAlphaNumeric(int length)
    {
        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        return new string(
            Enumerable.Range(0, length)
                .Select(_ => characters[Random.Shared.Next(characters.Length)]).ToArray()
        );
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

    private static int GenerateICCIDCheckSum(string value)
    {
        var sum = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var digit = value[i] - '0';
            var doubled = i % 2 != 0 ? digit * 2 : digit;
            sum += doubled > 9 ? doubled - 9 : doubled;
        }

        return sum * 9 % 10;
    }

    private static string LuhnCheckDigit(string value)
    {
        var sum = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var digit = value[i] - '0';
            var doubled = i % 2 != 0 ? digit * 2 : digit;
            sum += doubled > 9 ? doubled - 9 : doubled;
        }

        return ((10 - sum % 10) % 10).ToString();
    }

    private static IReadOnlyDictionary<string, int> BuildPhoneNumberLengths()
    {
        var lengths = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Niue"] = 8,
            ["Guadeloupe"] = 16
        };

        AddPhoneNumberLengths(lengths, 9, "Faroe Islands", "Armenia", "Andorra", "Tonga", "Cook Islands", "Kiribati");
        AddPhoneNumberLengths(lengths, 10, "Guinea Bissau", "Greenland", "Sweden", "Saint-Pierre and Miquelon", "Venezuela", "New Caledonia", "French Polynesia", "Sri Lanka");
        AddPhoneNumberLengths(lengths, 11, "Gambia", "Liberia", "Cape Verde", "Gabon", "Seychelles", "Madagascar", "Comoros", "Eritrea", "Iceland", "Finland", "Liechtenstein", "Denmark", "Norway", "Belize", "Argentina", "Suriname", "Singapore", "Brunei", "Solomon Islands", "Vanuatu", "Fiji", "Palau", "Samoa", "Micronesia", "Maldives", "Bhutan", "Turkmenistan");
        AddPhoneNumberLengths(lengths, 12, "Kazakhstan", "Tunisia", "Mauritania", "Mali", "Ivory Coast", "Burkina Faso", "Niger", "Togo", "Benin", "Mauritius", "Sierra Leone", "Nigeria", "Chad", "Burundi", "Mozambique", "Central African Republic", "Djibouti", "Lesotho", "Botswana", "Swaziland", "South Africa", "Monaco", "Netherlands", "Belgium", "France", "Spain", "Gibraltar", "Albania", "Malta", "Cyprus", "Hungary", "Lithuania", "Latvia", "Estonia", "Moldova", "Montenegro", "Bosnia and Herzegovina", "Macedonia", "Romania", "Switzerland", "Poland", "Guatemala", "Honduras", "Nicaragua", "Costa Rica", "Panama", "Haiti", "Peru", "Cuba", "Chile", "Colombia", "Paraguay", "Uruguay", "Malaysia", "Australia", "New Zealand", "Thailand", "East Timor", "Papua New Guinea", "Viet Nam", "Hongkong", "Macao", "Afghanistan", "Lebanon", "Kuwait", "Oman", "Bahrain", "Qatar", "Mongolia");
        AddPhoneNumberLengths(lengths, 13, "Morocco", "Algeria", "Senegal", "Guinea", "Ghana", "Cameroon", "Equatorial Guinea", "Republic of Congo", "Democratic Republic of Congo", "Angola", "Zambia", "Sudan", "Rwanda", "Somalia", "Kenya", "Tanzania", "Uganda", "Reunion", "Zimbabwe", "Belarus", "Namibia", "Malawi", "Portugal", "Luxembourg", "Ireland", "Bulgaria", "Ukraine", "Serbia", "Croatia", "Slovenia", "Czech Republic", "Slovakia", "El Salvador", "Bolivia", "Ecuador", "Jordan", "Saudi Arabia", "Yemen", "United Arab Emirates", "Israel", "Tajikistan", "Azerbaijan", "Georgia", "Kyrgyzstan", "Uzbekistan");
        AddPhoneNumberLengths(lengths, 14, "China", "Bangladesh", "Taiwan", "Turkey");

        return lengths;
    }

    private static void AddPhoneNumberLengths(IDictionary<string, int> lengths, int length, params string[] countries)
    {
        foreach (var country in countries)
        {
            lengths[country] = length;
        }
    }
}
