using System.Text.Json.Serialization;

namespace H2PHONE.Core.Models.ProviderConfig
{
    public sealed class ProviderConfig
    {
        public ProxySettings Proxy { get; set; } = new();

        public GmailSettings Gmail { get; set; } = new();

        public PhoneSettings Phone { get; set; } = new();

        public ModemSettings Modem { get; set; } = new();

        public List<FallbackCodeItem> FallbackCodes { get; set; } = new();

        [JsonPropertyName("fallbackCode")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? LegacyFallbackCode { get; set; }

        public List<CodeSetConfig> CodeConfigs { get; set; } = new();

        [JsonPropertyName("linkConfigs")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<CodeSetConfig>? LegacyCodeConfigs { get; set; }

        public List<ScheduleConfig> ScheduleConfigs { get; set; } = new();
    }

    public sealed class ModemSettings
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public sealed class FallbackCodeItem
    {
        public string Id { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public bool Enabled { get; set; }
    }

    public sealed class CodeSetConfig
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<CodeSetItem> Codes { get; set; } = new();

        [JsonPropertyName("links")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<CodeSetItem>? LegacyCodes { get; set; }
    }

    public sealed class CodeSetItem
    {
        public string Value { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
        public int Quota { get; set; } = 1;
        public int? QuotaMin { get; set; }
        public int? QuotaMax { get; set; }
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

        public string DeviceId { get; set; } = string.Empty;
    }

    public abstract class BaseProvider
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public bool Enabled { get; set; } = true;

        public int Priority { get; set; }

        public string BaseUrl { get; set; } = string.Empty;

        public bool SwitchProviderWhenFailed { get; set; } = true;

        public bool BalanceEnabled { get; set; }

        public string GetBalanceMethod { get; set; } = "GET";

        public string GetBalanceUrl { get; set; } = string.Empty;

        public string GetBalanceBearerToken { get; set; } = string.Empty;

        public string GetBalanceHeaders { get; set; } = string.Empty;

        public string GetBalanceBody { get; set; } = string.Empty;

        public string BalanceResponsePath { get; set; } = string.Empty;

        public string BalanceCurrency { get; set; } = "VND";
    }

    public sealed class ProxyProvider : BaseProvider
    {
        public List<ProviderApiKey> ApiKeys { get; set; } = new();

        public string GetProxyMethod { get; set; } = "GET";
        public string GetProxyBearerToken { get; set; } = string.Empty;
        public string GetProxyHeaders { get; set; } = string.Empty;
        public string GetProxyBody { get; set; } = string.Empty;

        public string GetProxyUrl { get; set; } = string.Empty;

        public string ProxyResponsePath { get; set; } = string.Empty;

        public int GetProxyRetryPerProvider { get; set; } = 1;

        public int GetProxyDelaySeconds { get; set; }
    }

    public sealed class GmailProvider : BaseProvider
    {
        public string ApiKey { get; set; } = string.Empty;

        [JsonPropertyName("apiKeys")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<ProviderApiKey>? LegacyApiKeys { get; set; }

        public string ServiceCode { get; set; } = string.Empty;

        public string GetAccountMethod { get; set; } = "GET";
        public string GetAccountBearerToken { get; set; } = string.Empty;
        public string GetAccountHeaders { get; set; } = string.Empty;
        public string GetAccountBody { get; set; } = string.Empty;

        public string GetAccountUrl { get; set; } = string.Empty;

        public string GetOtpMethod { get; set; } = "GET";
        public string GetOtpBearerToken { get; set; } = string.Empty;
        public string GetOtpHeaders { get; set; } = string.Empty;
        public string GetOtpBody { get; set; } = string.Empty;

        public string GetOtpUrl { get; set; } = string.Empty;

        public string AccountResponsePath { get; set; } = string.Empty;

        public string GetAccountRequestIdResponsePath { get; set; } = string.Empty;

        public string OtpResponsePath { get; set; } = string.Empty;

        public int GetAccountRetryPerProvider { get; set; } = 1;

        public int GetAccountDelaySeconds { get; set; }

        public int GetOtpRetryPerProvider { get; set; } = 1;

        public int GetOtpDelaySeconds { get; set; }

        public int GetOtpFailedCyclesBeforeSwitch { get; set; } = 1;
    }

    public sealed class PhoneProvider : BaseProvider
    {
        public string ApiKey { get; set; } = string.Empty;

        [JsonPropertyName("apiKeys")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<ProviderApiKey>? LegacyApiKeys { get; set; }

        public string ServiceCode { get; set; } = string.Empty;

        public string GetPhoneMethod { get; set; } = "GET";
        public string GetPhoneBearerToken { get; set; } = string.Empty;
        public string GetPhoneHeaders { get; set; } = string.Empty;
        public string GetPhoneBody { get; set; } = string.Empty;

        public string GetPhoneUrl { get; set; } = string.Empty;

        public string GetOtpMethod { get; set; } = "GET";
        public string GetOtpBearerToken { get; set; } = string.Empty;
        public string GetOtpHeaders { get; set; } = string.Empty;
        public string GetOtpBody { get; set; } = string.Empty;

        public string GetOtpUrl { get; set; } = string.Empty;

        public string PhoneResponsePath { get; set; } = string.Empty;

        public string GetPhoneRequestIdResponsePath { get; set; } = string.Empty;

        public string OtpResponsePath { get; set; } = string.Empty;

        public int GetPhoneRetryPerProvider { get; set; } = 1;

        public int GetPhoneDelaySeconds { get; set; }

        public int GetOtpRetryPerProvider { get; set; } = 1;

        public int GetOtpDelaySeconds { get; set; }
    }
}
