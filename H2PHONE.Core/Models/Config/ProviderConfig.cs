namespace H2PHONE.Core.Models.Config
{
    public sealed class ProviderConfig
{
    public ProxySettings Proxy { get; set; } = new();

    public GmailSettings Gmail { get; set; } = new();

    public PhoneSettings Phone { get; set; } = new();

    public List<LinkSetConfig> LinkConfigs { get; set; } = new();

    public List<ScheduleConfig> ScheduleConfigs { get; set; } = new();
}

public sealed class LinkSetConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<LinkSetItem> Links { get; set; } = new();
}

public sealed class LinkSetItem
{
    public string Value { get; set; } = string.Empty;
    public int Quota { get; set; } = 1;
    public bool Enabled { get; set; } = true;
}

public sealed class ScheduleConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CycleLength { get; set; } = 1;
    public List<ScheduleGroup> Groups { get; set; } = new();
}

public sealed class ScheduleGroup
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Positions { get; set; } = string.Empty;
}

public sealed class ProxySettings
{
    public List<ProxyProvider> Providers { get; set; } = new();
}

public sealed class GmailSettings
{
    public List<GmailProvider> Providers { get; set; } = new();
}

public sealed class PhoneSettings
{
    public List<PhoneProvider> Providers { get; set; } = new();
}

public sealed class ProviderApiKey
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;
}

public abstract class BaseProvider
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public int Priority { get; set; }

    public bool SwitchProviderWhenAllDevicesFailed { get; set; } = true;
}

public sealed class ProxyProvider : BaseProvider
{
    public List<ProviderApiKey> ApiKeys { get; set; } = new();

    public string GetProxyUrl { get; set; } = string.Empty;

    public string ProxyResponsePath { get; set; } = string.Empty;

    public int GetProxyRetryPerProvider { get; set; } = 1;

    public int GetProxyDelaySeconds { get; set; }
}

public sealed class GmailProvider : BaseProvider
{
    public string ApiKey { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("apiKeys")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<ProviderApiKey>? LegacyApiKeys { get; set; }

    public string ServiceCode { get; set; } = string.Empty;

    public string GetAccountUrl { get; set; } = string.Empty;

    public string GetOtpUrl { get; set; } = string.Empty;

    public string AccountResponsePath { get; set; } = string.Empty;

    public string RequestIdResponsePath { get; set; } = string.Empty;

    public string OtpResponsePath { get; set; } = string.Empty;

    public int GetAccountRetryPerProvider { get; set; } = 1;

    public int GetAccountDelaySeconds { get; set; }

    public int GetOtpRetryPerProvider { get; set; } = 1;

    public int GetOtpDelaySeconds { get; set; }
}

public sealed class PhoneProvider : BaseProvider
{
    public string ApiKey { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonPropertyName("apiKeys")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<ProviderApiKey>? LegacyApiKeys { get; set; }

    public string ServiceCode { get; set; } = string.Empty;

    public string GetPhoneUrl { get; set; } = string.Empty;

    public string GetOtpUrl { get; set; } = string.Empty;

    public string PhoneResponsePath { get; set; } = string.Empty;

    public string RequestIdResponsePath { get; set; } = string.Empty;

    public string OtpResponsePath { get; set; } = string.Empty;

    public int GetPhoneRetryPerProvider { get; set; } = 1;

    public int GetPhoneDelaySeconds { get; set; }

    public int GetOtpRetryPerProvider { get; set; } = 1;

    public int GetOtpDelaySeconds { get; set; }
}
}
