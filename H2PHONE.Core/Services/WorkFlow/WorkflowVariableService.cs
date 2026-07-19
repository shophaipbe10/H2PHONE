using H2PHONE.Core.Models.Config;
using H2PHONE.Core.Models.Proxy;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.Config;
using H2PHONE.Core.Services.Proxy;
using H2PHONE.Core.Services.WorkFlow.Helpers;
using System.Net.Http;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class WorkflowVariableService
    {
        private static readonly HttpClient HttpClient = new();

        private readonly ConfigService _configService;
        private readonly ProxyService _proxyService;

        public WorkflowVariableService(
            ConfigService configService,
            ProxyService proxyService
        )
        {
            _configService = configService;
            _proxyService = proxyService;
        }

        public async Task GetVariableAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            GetVariableConfig? config =
                WorkflowNodeConfigParser
                    .Parse<GetVariableConfigWrapper>(node)?
                    .GetVariable;

            if (config == null)
            {
                throw new Exception(
                    "Get Variable thiếu config"
                );
            }

            string variableType =
                config.VariableType?
                    .Trim()
                    .ToLowerInvariant()
                ?? string.Empty;

            switch (variableType)
            {
                case "proxy":
                    await GetProxyAsync(
                        deviceId,
                        variables
                    );
                    return;

                case "phone":
                    await GetPhoneAsync(
                        deviceId,
                        variables
                    );
                    return;

                case "phone_otp":
                    await GetPhoneOtpAsync(
                        deviceId,
                        variables
                    );
                    return;

                case "gmail":
                    await GetGmailAsync(
                        deviceId,
                        variables
                    );
                    return;

                case "gmail_otp":
                    await GetGmailOtpAsync(
                        deviceId,
                        variables
                    );
                    return;

                default:
                    throw new Exception(
                        $"Get Variable type không hợp lệ: {variableType}"
                    );
            }
        }

        public async Task<string> EnsureProxyAsync(
            string deviceId,
            Dictionary<string, object?> variables
        )
        {
            string existedProxy =
                WorkflowVariableHelper.GetText(
                    variables,
                    "proxy"
                );

            if (!string.IsNullOrWhiteSpace(existedProxy))
            {
                return existedProxy;
            }

            await GetProxyAsync(
                deviceId,
                variables
            );

            return WorkflowVariableHelper.GetText(
                variables,
                "proxy",
                required: true
            );
        }

        private async Task GetProxyAsync(
            string deviceId,
            Dictionary<string, object?> variables
        )
        {
            ProxyDeviceConfig? deviceConfig =
                await _proxyService
                    .GetByDeviceIdAsync(deviceId);

            if (deviceConfig?.Enabled != true)
            {
                deviceConfig = null;
            }

            if (
                deviceConfig != null &&
                !string.IsNullOrWhiteSpace(
                    deviceConfig.Proxy
                )
            )
            {
                variables["proxy"] =
                    deviceConfig.Proxy.Trim();

                variables["proxyDeviceConfigId"] =
                    deviceConfig.Id;

                variables["proxyProviderId"] =
                    deviceConfig.ProviderId;

                variables["proxyProviderApiKeyId"] =
                    deviceConfig.ProviderApiKeyId;

                return;
            }

            List<ProxyProvider> providers =
                await _configService
                    .GetEnabledProxyProvidersAsync();

            providers = PrioritizeProvider(
                providers,
                deviceConfig?.ProviderId
            );

            (
                ProxyResult result,
                ProxyProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string? preferredApiKeyId =
                        deviceConfig != null &&
                        string.Equals(
                            currentProvider.Id,
                            deviceConfig.ProviderId,
                            StringComparison.OrdinalIgnoreCase
                        )
                            ? deviceConfig.ProviderApiKeyId
                            : null;

                    ProviderApiKey providerApiKey =
                        ResolveProviderApiKey(
                            currentProvider,
                            preferredApiKeyId
                        );

                    string url = BuildUrl(
                        currentProvider.GetProxyUrl,
                        providerApiKey.ApiKey,
                        serviceCode: null,
                        deviceId,
                        requestId: null,
                        variables
                    );

                    string responseText =
                        await SendGetWithRetryAsync(
                            url,
                            currentProvider
                                .GetProxyRetryPerProvider,
                            currentProvider
                                .GetProxyDelaySeconds,
                            currentProvider.Name
                        );

                    string proxy =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .ProxyResponsePath,
                            "proxy"
                        );

                    return new ProxyResult
                    {
                        Proxy = proxy,
                        ProviderApiKey = providerApiKey
                    };
                }
            );

            variables["proxy"] =
                result.Proxy;

            variables["proxyProviderId"] =
                provider.Id;

            variables["proxyProviderName"] =
                provider.Name;

            variables["proxyProviderApiKeyId"] =
                result.ProviderApiKey.Id;

            variables["proxyProviderApiKeyName"] =
                result.ProviderApiKey.Name;

            if (deviceConfig != null)
            {
                variables["proxyDeviceConfigId"] =
                    deviceConfig.Id;
            }
        }

        private async Task GetPhoneAsync(
            string deviceId,
            Dictionary<string, object?> variables
        )
        {
            List<PhoneProvider> providers =
                await _configService
                    .GetEnabledPhoneProvidersAsync();

            (
                PhoneAccountResult result,
                PhoneProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    ProviderApiKey providerApiKey =
                        ResolveProviderApiKey(
                            currentProvider
                        );

                    string url = BuildUrl(
                        currentProvider.GetPhoneUrl,
                        providerApiKey.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId: null,
                        variables
                    );

                    string responseText =
                        await SendGetWithRetryAsync(
                            url,
                            currentProvider
                                .GetPhoneRetryPerProvider,
                            currentProvider
                                .GetPhoneDelaySeconds,
                            currentProvider.Name
                        );

                    string phone =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .PhoneResponsePath,
                            "số điện thoại"
                        );

                    string requestId =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .RequestIdResponsePath,
                            "requestId"
                        );

                    return new PhoneAccountResult
                    {
                        Phone = phone,
                        RequestId = requestId,
                        ProviderApiKey = providerApiKey
                    };
                }
            );

            variables["phone"] =
                result.Phone;

            variables["phoneRequestId"] =
                result.RequestId;

            variables["phoneProviderId"] =
                provider.Id;

            variables["phoneProviderName"] =
                provider.Name;

            variables["phoneProviderApiKeyId"] =
                result.ProviderApiKey.Id;

            variables["phoneProviderApiKeyName"] =
                result.ProviderApiKey.Name;
        }

        private async Task GetPhoneOtpAsync(
            string deviceId,
            Dictionary<string, object?> variables
        )
        {
            string requestId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "phoneRequestId",
                    required: true
                );

            string providerId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "phoneProviderId"
                );

            string providerApiKeyId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "phoneProviderApiKeyId"
                );

            List<PhoneProvider> providers =
                await _configService
                    .GetEnabledPhoneProvidersAsync();

            providers = PrioritizeProvider(
                providers,
                providerId
            );

            (
                OtpResult result,
                PhoneProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string? preferredApiKeyId =
                        string.Equals(
                            currentProvider.Id,
                            providerId,
                            StringComparison.OrdinalIgnoreCase
                        )
                            ? providerApiKeyId
                            : null;

                    ProviderApiKey providerApiKey =
                        ResolveProviderApiKey(
                            currentProvider,
                            preferredApiKeyId
                        );

                    string url = BuildUrl(
                        currentProvider.GetOtpUrl,
                        providerApiKey.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId,
                        variables
                    );

                    string responseText =
                        await SendGetWithRetryAsync(
                            url,
                            currentProvider
                                .GetOtpRetryPerProvider,
                            currentProvider
                                .GetOtpDelaySeconds,
                            currentProvider.Name
                        );

                    string otp =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .OtpResponsePath,
                            "OTP điện thoại"
                        );

                    return new OtpResult
                    {
                        Otp = otp,
                        ProviderApiKey = providerApiKey
                    };
                }
            );

            variables["otp"] =
                result.Otp;

            variables["phoneOtp"] =
                result.Otp;

            variables["phoneProviderId"] =
                provider.Id;

            variables["phoneProviderName"] =
                provider.Name;

            variables["phoneProviderApiKeyId"] =
                result.ProviderApiKey.Id;

            variables["phoneProviderApiKeyName"] =
                result.ProviderApiKey.Name;
        }

        private async Task GetGmailAsync(
            string deviceId,
            Dictionary<string, object?> variables
        )
        {
            List<GmailProvider> providers =
                await _configService
                    .GetEnabledGmailProvidersAsync();

            (
                GmailAccountResult result,
                GmailProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    ProviderApiKey providerApiKey =
                        ResolveProviderApiKey(
                            currentProvider
                        );

                    string url = BuildUrl(
                        currentProvider.GetAccountUrl,
                        providerApiKey.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId: null,
                        variables
                    );

                    string responseText =
                        await SendGetWithRetryAsync(
                            url,
                            currentProvider
                                .GetAccountRetryPerProvider,
                            currentProvider
                                .GetAccountDelaySeconds,
                            currentProvider.Name
                        );

                    string account =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .AccountResponsePath,
                            "tài khoản Gmail"
                        );

                    string requestId =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .RequestIdResponsePath,
                            "requestId Gmail"
                        );

                    (
                        string email,
                        string password
                    ) = ParseGmailAccount(account);

                    return new GmailAccountResult
                    {
                        Account = account,
                        Email = email,
                        Password = password,
                        RequestId = requestId,
                        ProviderApiKey = providerApiKey
                    };
                }
            );

            variables["gmail"] =
                string.IsNullOrWhiteSpace(result.Email)
                    ? result.Account
                    : result.Email;

            variables["email"] =
                string.IsNullOrWhiteSpace(result.Email)
                    ? result.Account
                    : result.Email;

            variables["gmailAccount"] =
                result.Account;

            if (
                !string.IsNullOrWhiteSpace(
                    result.Password
                )
            )
            {
                variables["gmailPassword"] =
                    result.Password;
            }

            variables["gmailRequestId"] =
                result.RequestId;

            variables["gmailProviderId"] =
                provider.Id;

            variables["gmailProviderName"] =
                provider.Name;

            variables["gmailProviderApiKeyId"] =
                result.ProviderApiKey.Id;

            variables["gmailProviderApiKeyName"] =
                result.ProviderApiKey.Name;
        }

        private async Task GetGmailOtpAsync(
            string deviceId,
            Dictionary<string, object?> variables
        )
        {
            string requestId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "gmailRequestId",
                    required: true
                );

            string providerId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "gmailProviderId"
                );

            string providerApiKeyId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "gmailProviderApiKeyId"
                );

            List<GmailProvider> providers =
                await _configService
                    .GetEnabledGmailProvidersAsync();

            providers = PrioritizeProvider(
                providers,
                providerId
            );

            (
                OtpResult result,
                GmailProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string? preferredApiKeyId =
                        string.Equals(
                            currentProvider.Id,
                            providerId,
                            StringComparison.OrdinalIgnoreCase
                        )
                            ? providerApiKeyId
                            : null;

                    ProviderApiKey providerApiKey =
                        ResolveProviderApiKey(
                            currentProvider,
                            preferredApiKeyId
                        );

                    string url = BuildUrl(
                        currentProvider.GetOtpUrl,
                        providerApiKey.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId,
                        variables
                    );

                    string responseText =
                        await SendGetWithRetryAsync(
                            url,
                            currentProvider
                                .GetOtpRetryPerProvider,
                            currentProvider
                                .GetOtpDelaySeconds,
                            currentProvider.Name
                        );

                    string otp =
                        ExtractRequiredText(
                            responseText,
                            currentProvider
                                .OtpResponsePath,
                            "OTP Gmail"
                        );

                    return new OtpResult
                    {
                        Otp = otp,
                        ProviderApiKey = providerApiKey
                    };
                }
            );

            variables["otp"] =
                result.Otp;

            variables["gmailOtp"] =
                result.Otp;

            variables["gmailProviderId"] =
                provider.Id;

            variables["gmailProviderName"] =
                provider.Name;

            variables["gmailProviderApiKeyId"] =
                result.ProviderApiKey.Id;

            variables["gmailProviderApiKeyName"] =
                result.ProviderApiKey.Name;
        }


        private static ProviderApiKey ResolveProviderApiKey(
            BaseProvider provider,
            string? preferredApiKeyId = null
        )
        {
            provider.ApiKeys ??=
                new List<ProviderApiKey>();

            if (
                !string.IsNullOrWhiteSpace(
                    preferredApiKeyId
                )
            )
            {
                ProviderApiKey? preferredApiKey =
                    provider.ApiKeys.FirstOrDefault(
                        item =>
                            string.Equals(
                                item.Id,
                                preferredApiKeyId.Trim(),
                                StringComparison.OrdinalIgnoreCase
                            )
                    );

                if (preferredApiKey == null)
                {
                    throw new Exception(
                        $"API key {preferredApiKeyId} không tồn tại " +
                        $"trong Provider {provider.Name}"
                    );
                }

                if (
                    string.IsNullOrWhiteSpace(
                        preferredApiKey.ApiKey
                    )
                )
                {
                    throw new Exception(
                        $"API key {preferredApiKey.Name} của " +
                        $"Provider {provider.Name} đang trống"
                    );
                }

                return preferredApiKey;
            }

            ProviderApiKey? defaultApiKey =
                provider.ApiKeys.FirstOrDefault(
                    item =>
                        !string.IsNullOrWhiteSpace(
                            item.ApiKey
                        )
                );

            if (defaultApiKey == null)
            {
                throw new Exception(
                    $"Provider {provider.Name} " +
                    $"chưa có API key hợp lệ"
                );
            }

            return defaultApiKey;
        }

        private static List<TProvider> PrioritizeProvider<TProvider>(
            List<TProvider> providers,
            string? preferredProviderId
        )
            where TProvider : BaseProvider
        {
            if (providers.Count == 0)
            {
                return providers;
            }

            if (string.IsNullOrWhiteSpace(preferredProviderId))
            {
                return providers;
            }

            TProvider? preferredProvider =
                providers.FirstOrDefault(
                    item =>
                        string.Equals(
                            item.Id,
                            preferredProviderId.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        )
                );

            if (preferredProvider == null)
            {
                return providers;
            }

            return new[] { preferredProvider }
                .Concat(
                    providers.Where(
                        item =>
                            !string.Equals(
                                item.Id,
                                preferredProvider.Id,
                                StringComparison.OrdinalIgnoreCase
                            )
                    )
                )
                .ToList();
        }

        private static async Task<(TResult Result, TProvider Provider)>
            ExecuteProvidersAsync<TProvider, TResult>(
                List<TProvider> providers,
                Func<TProvider, Task<TResult>> action
            )
            where TProvider : BaseProvider
        {
            if (providers.Count == 0)
            {
                throw new Exception(
                    "Chưa có Provider nào đang bật"
                );
            }

            List<string> errors = new();

            foreach (TProvider provider in providers)
            {
                try
                {
                    TResult result =
                        await action(provider);

                    return (
                        result,
                        provider
                    );
                }
                catch (Exception ex)
                {
                    errors.Add(
                        $"{provider.Name}: {ex.Message}"
                    );

                    if (
                        !provider
                            .SwitchProviderWhenAllDevicesFailed
                    )
                    {
                        break;
                    }
                }
            }

            throw new Exception(
                errors.Count == 0
                    ? "Không lấy được dữ liệu từ Provider"
                    : string.Join(" | ", errors)
            );
        }

        private static async Task<string> SendGetWithRetryAsync(
            string url,
            int retryCount,
            int delaySeconds,
            string providerName
        )
        {
            int safeRetryCount =
                Math.Max(1, retryCount);

            int safeDelaySeconds =
                Math.Max(0, delaySeconds);

            Exception? lastException = null;

            for (
                int attempt = 1;
                attempt <= safeRetryCount;
                attempt++
            )
            {
                try
                {
                    using HttpResponseMessage response =
                        await HttpClient.GetAsync(url);

                    string responseText =
                        await response.Content
                            .ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception(
                            $"HTTP {(int)response.StatusCode}: {responseText}"
                        );
                    }

                    return responseText;
                }
                catch (Exception ex)
                {
                    lastException = ex;

                    if (
                        attempt < safeRetryCount &&
                        safeDelaySeconds > 0
                    )
                    {
                        await Task.Delay(
                            TimeSpan.FromSeconds(
                                safeDelaySeconds
                            )
                        );
                    }
                }
            }

            throw new Exception(
                $"Provider {providerName} thất bại sau " +
                $"{safeRetryCount} lần: {lastException?.Message}"
            );
        }

        private static string BuildUrl(
            string? template,
            string? apiKey,
            string? serviceCode,
            string deviceId,
            string? requestId,
            IReadOnlyDictionary<string, object?> variables
        )
        {
            string url =
                WorkflowVariableHelper.ReplaceVariables(
                    template,
                    variables
                )
                .Trim();

            if (string.IsNullOrWhiteSpace(url))
            {
                throw new Exception(
                    "Provider chưa cấu hình URL"
                );
            }

            return url
                .Replace(
                    "{{apiKey}}",
                    Uri.EscapeDataString(apiKey ?? string.Empty),
                    StringComparison.OrdinalIgnoreCase
                )
                .Replace(
                    "{{serviceCode}}",
                    Uri.EscapeDataString(serviceCode ?? string.Empty),
                    StringComparison.OrdinalIgnoreCase
                )
                .Replace(
                    "{{deviceId}}",
                    Uri.EscapeDataString(deviceId),
                    StringComparison.OrdinalIgnoreCase
                )
                .Replace(
                    "{{requestId}}",
                    Uri.EscapeDataString(requestId ?? string.Empty),
                    StringComparison.OrdinalIgnoreCase
                );
        }

        private static string ExtractRequiredText(
            string responseText,
            string? responsePath,
            string title
        )
        {
            object? value =
                WorkflowJsonHelper.ExtractValue(
                    responseText,
                    responsePath
                );

            string text =
                value?.ToString()?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new Exception(
                    $"Không tìm thấy {title} tại path: {responsePath}"
                );
            }

            return text;
        }

        private static (
            string Email,
            string Password
        ) ParseGmailAccount(
            string account
        )
        {
            string value = account.Trim();

            string[] separators =
            {
                "|",
                ";",
                ","
            };

            foreach (string separator in separators)
            {
                string[] parts = value.Split(
                    separator,
                    2,
                    StringSplitOptions.TrimEntries
                );

                if (
                    parts.Length == 2 &&
                    parts[0].Contains('@')
                )
                {
                    return (
                        parts[0],
                        parts[1]
                    );
                }
            }

            int colonIndex =
                value.IndexOf(':');

            if (
                colonIndex > 0 &&
                value[..colonIndex].Contains('@')
            )
            {
                return (
                    value[..colonIndex].Trim(),
                    value[(colonIndex + 1)..].Trim()
                );
            }

            return value.Contains('@')
                ? (value, string.Empty)
                : (string.Empty, string.Empty);
        }

        private sealed class ProxyResult
        {
            public string Proxy { get; init; } =
                string.Empty;

            public ProviderApiKey ProviderApiKey
            {
                get;
                init;
            } = new();
        }

        private sealed class PhoneAccountResult
        {
            public string Phone { get; init; } =
                string.Empty;

            public string RequestId { get; init; } =
                string.Empty;

            public ProviderApiKey ProviderApiKey
            {
                get;
                init;
            } = new();
        }

        private sealed class GmailAccountResult
        {
            public string Account { get; init; } =
                string.Empty;

            public string Email { get; init; } =
                string.Empty;

            public string Password { get; init; } =
                string.Empty;

            public string RequestId { get; init; } =
                string.Empty;

            public ProviderApiKey ProviderApiKey
            {
                get;
                init;
            } = new();
        }

        private sealed class OtpResult
        {
            public string Otp { get; init; } =
                string.Empty;

            public ProviderApiKey ProviderApiKey
            {
                get;
                init;
            } = new();
        }
    }
}
