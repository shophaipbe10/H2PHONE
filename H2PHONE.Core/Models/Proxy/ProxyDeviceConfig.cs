namespace H2PHONE.Core.Models.Proxy
{
    public sealed class ProxyDeviceConfig
    {
        public string Id { get; set; } = string.Empty;

        public string DeviceId { get; set; } = string.Empty;

        public string ProviderId { get; set; } = string.Empty;

        public string ProviderApiKeyId { get; set; } = string.Empty;

        public string Proxy { get; set; } = string.Empty;

        public string? Note { get; set; }

        public bool Enabled { get; set; } = true;
    }
}
