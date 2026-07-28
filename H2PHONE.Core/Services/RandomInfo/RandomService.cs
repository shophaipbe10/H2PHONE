using H2PHONE.Core.Models.RandomInfo;
using System;
using System.Collections.Generic;

namespace H2PHONE.Core.Services.RandomInfo;

public static class RandomService
{
    private const string HexCharacters = "0123456789ABCDEF";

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

    public static string GenerateMacAddress() => GenerateMacAddress(null, 6);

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

    private static T Pick<T>(IReadOnlyList<T> values) => values[Random.Shared.Next(values.Count)];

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
