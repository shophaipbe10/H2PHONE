namespace H2.Server.Android.Models.ProviderConfig
{
    public sealed class ProviderBalance
    {
        public string ProviderId { get; set; } = string.Empty;

        public string ProviderName { get; set; } = string.Empty;

        public string ProviderType { get; set; } = string.Empty;

        public decimal? Balance { get; set; }

        public string Currency { get; set; } = string.Empty;

        public bool Success { get; set; }

        public string ErrorMessage { get; set; } = string.Empty;

        public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
