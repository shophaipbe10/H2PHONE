using System.Text.Json.Serialization;

namespace H2.Server.Android.Models.ProviderConfig
{
    public sealed class ProviderConfig
    {
        public ProviderSettings<ProxyProvider> Proxy { get; set; } = new();

        public ProviderSettings<GmailProvider> Gmail { get; set; } = new();

        public ProviderSettings<PhoneProvider> Phone { get; set; } = new();

        public ModemSettings Modem { get; set; } = new();

        public IpLookupSettings IpLookup { get; set; } = new();

        public List<FallbackItem> Fallbacks { get; set; } = new();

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

    public sealed class IpLookupSettings
    {
        public List<IpLookupProvider>? Providers { get; set; }
        public string Url { get; set; } = "https://bulkgeoip.com/api/geoip.php";
        public string Method { get; set; } = "POST";
        public string BearerToken { get; set; } = string.Empty;
        public string Headers { get; set; } = string.Empty;
        public string Body { get; set; } = "{\"ips\":[\"{{host}}\"]}";
        public string IspPath { get; set; } = "results.{{host}}.records.isp";
        public string ProvincePath { get; set; } = "results.{{host}}.records.region.name";
        public string LocationPaths { get; set; } = "results.{{host}}.records.city\nresults.{{host}}.records.region.name\nresults.{{host}}.records.country_name";
        public string LocationSeparator { get; set; } = ", ";
    }

    public sealed class IpLookupProvider
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "BulkGeoIP";
        public bool Enabled { get; set; } = true;
        public int Priority { get; set; }
        public string BaseUrl { get; set; } = "https://bulkgeoip.com/api";
        public string Url { get; set; } = "{{baseUrl}}/geoip.php";
        public string Method { get; set; } = "POST";
        public string BearerToken { get; set; } = string.Empty;
        public string Headers { get; set; } = string.Empty;
        public string Body { get; set; } = "{\"ips\":[\"{{host}}\"]}";
        public string IspPath { get; set; } = "results.{{host}}.records.isp";
        public string ProvincePath { get; set; } = "results.{{host}}.records.region.name";
        public string LocationPaths { get; set; } = "results.{{host}}.records.city\nresults.{{host}}.records.region.name\nresults.{{host}}.records.country_name";
        public string LocationSeparator { get; set; } = ", ";
    }

    public sealed class FallbackItem
    {
        public string Id { get; set; } = string.Empty;
        public string Variable { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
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

    public class ProviderSettings<TProvider> where TProvider : BaseProvider
    {
        public List<TProvider> Providers { get; set; } = new();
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

        public int FailedCallsBeforeSwitch { get; set; } = 1;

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

        public bool ProxyAuthenticationEnabled { get; set; }
        public string ProxyFormat { get; set; } = "host:port:username:password";
        public string ProxyCustomFormat { get; set; } = string.Empty;
        public string ProxyUsername { get; set; } = string.Empty;
        public string ProxyPassword { get; set; } = string.Empty;
        public int ProxyBasePort { get; set; }
        public int ProxyBandwidthLimitMbps { get; set; }

        public int GetLocalPort(ProviderApiKey apiKey)
        {
            int index = ApiKeys.IndexOf(apiKey);
            if (index < 0 || ProxyBasePort < 1024 || ProxyBasePort > 65535 - index - 1)
                throw new InvalidOperationException("Cổng proxy của API key không hợp lệ");
            return ProxyBasePort + index + 1;
        }

        public int GetProxyRetryPerProvider { get; set; } = 1;

        public int GetProxyDelaySeconds { get; set; }
    }

    public abstract class OtpProvider : BaseProvider
    {
        public string ApiKey { get; set; } = string.Empty;

        [JsonPropertyName("apiKeys")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<ProviderApiKey>? LegacyApiKeys { get; set; }

        public string ServiceCode { get; set; } = string.Empty;

        public string GetOtpMethod { get; set; } = "GET";

        public string GetOtpBearerToken { get; set; } = string.Empty;

        public string GetOtpHeaders { get; set; } = string.Empty;

        public string GetOtpBody { get; set; } = string.Empty;

        public string GetOtpUrl { get; set; } = string.Empty;

        public string OtpResponsePath { get; set; } = string.Empty;

        public int GetOtpRetryPerProvider { get; set; } = 1;

        public int GetOtpDelaySeconds { get; set; }
    }

    public sealed class GmailProvider : OtpProvider
    {
        public string GetAccountMethod { get; set; } = "GET";
        public string GetAccountBearerToken { get; set; } = string.Empty;
        public string GetAccountHeaders { get; set; } = string.Empty;
        public string GetAccountBody { get; set; } = string.Empty;

        public string GetAccountUrl { get; set; } = string.Empty;

        public string AccountResponsePath { get; set; } = string.Empty;

        public string GetAccountRequestIdResponsePath { get; set; } = string.Empty;

        public int GetAccountRetryPerProvider { get; set; } = 1;

        public int GetAccountDelaySeconds { get; set; }
    }

    public sealed class PhoneProvider : OtpProvider
    {
        public string GetPhoneMethod { get; set; } = "GET";
        public string GetPhoneBearerToken { get; set; } = string.Empty;
        public string GetPhoneHeaders { get; set; } = string.Empty;
        public string GetPhoneBody { get; set; } = string.Empty;

        public string GetPhoneUrl { get; set; } = string.Empty;

        public string PhoneResponsePath { get; set; } = string.Empty;

        public string GetPhoneRequestIdResponsePath { get; set; } = string.Empty;

        public int GetPhoneRetryPerProvider { get; set; } = 1;

        public int GetPhoneDelaySeconds { get; set; }
    }
}
