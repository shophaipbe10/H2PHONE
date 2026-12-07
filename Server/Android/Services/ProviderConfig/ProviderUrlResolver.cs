namespace H2.Server.Android.Services.ProviderConfig
{
    public static class ProviderUrlResolver
    {
        public static string Resolve(string? baseUrl, string? endpoint)
        {
            string normalizedBaseUrl = baseUrl?.Trim().TrimEnd('/') ?? string.Empty;
            string normalizedEndpoint = (endpoint?.Trim() ?? string.Empty)
                .Replace(
                    "{{baseUrl}}",
                    normalizedBaseUrl,
                    StringComparison.OrdinalIgnoreCase
                );

            if (string.IsNullOrWhiteSpace(normalizedEndpoint))
            {
                throw new Exception("Provider chưa cấu hình URL");
            }

            if (TryGetHttpUri(normalizedEndpoint, out Uri? absoluteEndpoint))
            {
                return absoluteEndpoint!.ToString();
            }

            if (!TryGetHttpUri(normalizedBaseUrl, out _))
            {
                throw new Exception("Provider chưa cấu hình Base URL hợp lệ cho đường dẫn API");
            }

            Uri baseUri = new($"{normalizedBaseUrl.TrimEnd('/')}/");
            return new Uri(baseUri, normalizedEndpoint.TrimStart('/')).ToString();
        }

        private static bool TryGetHttpUri(string value, out Uri? uri)
        {
            bool valid =
                Uri.TryCreate(value, UriKind.Absolute, out uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

            if (!valid)
            {
                uri = null;
            }

            return valid;
        }
    }
}
