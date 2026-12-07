using H2.Server.Android.Models.ProviderConfig;
using ProviderConfigModel = H2.Server.Android.Models.ProviderConfig.ProviderConfig;
using H2.Server.Android.Services.Workflow.Helpers;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace H2.Server.Android.Services.ProviderConfig
{
    public sealed class ProviderBalanceService
    {
        private static readonly HttpClient HttpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        private readonly ProviderConfigService _providerConfigService;

        public ProviderBalanceService(
            ProviderConfigService providerConfigService
        )
        {
            _providerConfigService = providerConfigService;
        }

        public async Task<List<ProviderBalance>> GetBalancesAsync(
            CancellationToken cancellationToken = default
        )
        {
            ProviderConfigModel config =
                await _providerConfigService.GetProviderConfigAsync();

            List<BalanceProviderContext> providers = new();

            providers.AddRange(
                config.Proxy.Providers
                    .Where(IsBalanceProviderEnabled)
                    .Select(provider => new BalanceProviderContext(
                        provider,
                        "proxy",
                        provider.ApiKeys.FirstOrDefault()?.ApiKey ?? string.Empty,
                        string.Empty,
                        provider.BaseUrl
                    ))
            );

            providers.AddRange(
                config.Gmail.Providers
                    .Where(IsBalanceProviderEnabled)
                    .Select(provider => new BalanceProviderContext(
                        provider,
                        "gmail",
                        provider.ApiKey,
                        provider.ServiceCode,
                        provider.BaseUrl
                    ))
            );

            providers.AddRange(
                config.Phone.Providers
                    .Where(IsBalanceProviderEnabled)
                    .Select(provider => new BalanceProviderContext(
                        provider,
                        "phone",
                        provider.ApiKey,
                        provider.ServiceCode,
                        provider.BaseUrl
                    ))
            );

            ProviderBalance[] balances = await Task.WhenAll(
                providers
                    .OrderBy(item => item.Provider.Priority)
                    .ThenBy(item => item.Provider.Name)
                    .Select(item => GetBalanceAsync(item, cancellationToken))
            );

            return balances.ToList();
        }

        private static bool IsBalanceProviderEnabled(BaseProvider provider) =>
            provider.Enabled &&
            provider.BalanceEnabled &&
            !string.IsNullOrWhiteSpace(provider.GetBalanceUrl);

        private static async Task<ProviderBalance> GetBalanceAsync(
            BalanceProviderContext context,
            CancellationToken cancellationToken
        )
        {
            BaseProvider provider = context.Provider;
            DateTimeOffset checkedAt = DateTimeOffset.UtcNow;

            try
            {
                string url = ProviderUrlResolver.Resolve(
                    ReplaceProviderVariables(context.BaseUrl, context),
                    ReplaceProviderVariables(provider.GetBalanceUrl, context)
                );

                using HttpRequestMessage request = new(
                    new HttpMethod(provider.GetBalanceMethod),
                    url
                );

                string body = ReplaceProviderVariables(provider.GetBalanceBody, context);
                if (!string.IsNullOrWhiteSpace(body))
                {
                    string mediaType = LooksLikeJson(body)
                        ? "application/json"
                        : "text/plain";
                    request.Content = new StringContent(body, Encoding.UTF8, mediaType);
                }

                string bearerToken = ReplaceProviderVariables(
                    provider.GetBalanceBearerToken,
                    context
                );
                if (!string.IsNullOrWhiteSpace(bearerToken))
                {
                    string token = bearerToken.StartsWith(
                        "Bearer ",
                        StringComparison.OrdinalIgnoreCase
                    )
                        ? bearerToken[7..].Trim()
                        : bearerToken.Trim();

                    request.Headers.Authorization =
                        new AuthenticationHeaderValue("Bearer", token);
                }

                AddHeaders(
                    request,
                    ReplaceProviderVariables(provider.GetBalanceHeaders, context)
                );

                using HttpResponseMessage response = await HttpClient.SendAsync(
                    request,
                    cancellationToken
                );

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"HTTP {(int)response.StatusCode}");
                }

                string responseText = await response.Content.ReadAsStringAsync(
                    cancellationToken
                );
                object? value = WorkflowJsonHelper.ExtractValue(
                    responseText,
                    provider.BalanceResponsePath
                );

                if (!TryConvertBalance(value, out decimal balance))
                {
                    throw new Exception(
                        string.IsNullOrWhiteSpace(provider.BalanceResponsePath)
                            ? "Phản hồi không phải số dư hợp lệ"
                            : $"Không tìm thấy số dư tại path {provider.BalanceResponsePath}"
                    );
                }

                return CreateResult(
                    context,
                    checkedAt,
                    success: true,
                    balance: balance
                );
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return CreateResult(
                    context,
                    checkedAt,
                    success: false,
                    balance: null,
                    errorMessage: "API số dư hết thời gian phản hồi"
                );
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                return CreateResult(
                    context,
                    checkedAt,
                    success: false,
                    balance: null,
                    errorMessage: exception.Message
                );
            }
        }

        private static ProviderBalance CreateResult(
            BalanceProviderContext context,
            DateTimeOffset checkedAt,
            bool success,
            decimal? balance,
            string errorMessage = ""
        ) => new()
        {
            ProviderId = context.Provider.Id,
            ProviderName = context.Provider.Name,
            ProviderType = context.ProviderType,
            Balance = balance,
            Currency = context.Provider.BalanceCurrency,
            Success = success,
            ErrorMessage = errorMessage,
            CheckedAt = checkedAt
        };

        private static string ReplaceProviderVariables(
            string? template,
            BalanceProviderContext context
        ) => (template ?? string.Empty)
            .Replace("{{apiKey}}", context.ApiKey, StringComparison.OrdinalIgnoreCase)
            .Replace("{{serviceCode}}", context.ServiceCode, StringComparison.OrdinalIgnoreCase)
            .Trim();

        private static void AddHeaders(HttpRequestMessage request, string headersJson)
        {
            if (string.IsNullOrWhiteSpace(headersJson))
            {
                return;
            }

            Dictionary<string, JsonElement>? headers =
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(headersJson);

            foreach ((string name, JsonElement value) in headers ?? new())
            {
                string headerValue = value.ValueKind == JsonValueKind.String
                    ? value.GetString() ?? string.Empty
                    : value.ToString();

                if (!request.Headers.TryAddWithoutValidation(name, headerValue))
                {
                    request.Content ??= new StringContent(string.Empty);
                    request.Content.Headers.Remove(name);
                    request.Content.Headers.TryAddWithoutValidation(name, headerValue);
                }
            }
        }

        private static bool TryConvertBalance(object? value, out decimal balance)
        {
            switch (value)
            {
                case decimal decimalValue:
                    balance = decimalValue;
                    return true;
                case long longValue:
                    balance = longValue;
                    return true;
                case int intValue:
                    balance = intValue;
                    return true;
                case double doubleValue when double.IsFinite(doubleValue):
                    balance = Convert.ToDecimal(doubleValue);
                    return true;
                case float floatValue when float.IsFinite(floatValue):
                    balance = Convert.ToDecimal(floatValue);
                    return true;
            }

            string text = value?.ToString()?.Trim() ?? string.Empty;
            return decimal.TryParse(
                text,
                NumberStyles.Number | NumberStyles.AllowCurrencySymbol,
                CultureInfo.InvariantCulture,
                out balance
            );
        }

        private static bool LooksLikeJson(string value)
        {
            string trimmed = value.TrimStart();
            return trimmed.StartsWith('{') || trimmed.StartsWith('[');
        }

        private sealed record BalanceProviderContext(
            BaseProvider Provider,
            string ProviderType,
            string ApiKey,
            string ServiceCode,
            string BaseUrl
        );
    }
}
