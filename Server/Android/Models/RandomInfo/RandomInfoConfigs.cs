namespace H2.Server.Android.Models.RandomInfo;

public sealed class DeviceRandomConfig
{
    public List<DeviceBrandRandomConfig> Brands { get; set; } = [];

    public Dictionary<string, string> HuaweiPlatformByCode { get; set; } = [];
}

public sealed class DeviceBrandRandomConfig
{
    public string Brand { get; set; } = string.Empty;

    public string Manufacturer { get; set; } = string.Empty;

    public string[] TacPrefixes { get; set; } = [];
}

public sealed class WifiRandomConfig
{
    public string[] SsidPrefixes { get; set; } = [];

    public string[] SsidSuffixes { get; set; } = [];

    public string[] WifiMacOuiPrefixes { get; set; } = [];
}

public sealed class UsernamesRandomConfig
{
    public string[] LastNames { get; set; } = [];

    public string[] MiddleNames { get; set; } = [];

    public string[] FirstNames { get; set; } = [];
}

public sealed class PhoneNumberRandomConfig
{
    public List<PhoneNumberLengthGroupConfig> PhoneNumberLengthGroups { get; set; } = [];
}

public sealed class PhoneNumberLengthGroupConfig
{
    public int Length { get; set; }

    public string[] Countries { get; set; } = [];
}
