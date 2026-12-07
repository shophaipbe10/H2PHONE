using H2.Server.Android.Models.ProviderConfig;
using H2.Server.Android.Helpers;
using H2.Server.Android.Models.Workflow;
using H2.Server.Android.Requests.Workflow;
using H2.Server.Android.Services.ProviderConfig;
using H2.Server.Android.Services.Notifications;
using H2.Server.Android.Services.Workflow.Helpers;
using H2.Server.Android.Services.Proxy;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace H2.Server.Android.Services.Workflow
{
    public sealed class WorkflowVariableService
    {
        private static void TrackProvider(Dictionary<string, object?> variables, string name)
        {
            if (!variables.TryGetValue("cycleProviderNames", out object? value) ||
                value is not List<string> names)
            {
                names = new List<string>();
                variables["cycleProviderNames"] = names;
            }

            if (!string.IsNullOrWhiteSpace(name) &&
                !names.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                names.Add(name);
            }
        }

        private static readonly HttpClient HttpClient = new();
        private readonly ConcurrentDictionary<string, int> _failedProviderCalls =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, byte> _providersToRotate =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly ProviderConfigService _providerConfigService;
        private readonly WorkflowCancellationService _workflowCancellationService;
        private readonly TelegramNotificationService _telegramNotificationService;

        public WorkflowVariableService(
            ProviderConfigService providerConfigService,
            WorkflowCancellationService workflowCancellationService,
            TelegramNotificationService telegramNotificationService
        )
        {
            _providerConfigService = providerConfigService;
            _workflowCancellationService = workflowCancellationService;
            _telegramNotificationService = telegramNotificationService;
        }

        public async Task GetVariableAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Func<string, string?, Task>? onStatusChanged = null
        )
        {
            GetVariableConfigWrapper? configWrapper =
                WorkflowNodeConfigParser
                    .Parse<GetVariableConfigWrapper>(node);
            GetVariableConfig? config = configWrapper?.GetVariable;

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
                case "phone":
                    await GetPhoneAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true,
                        onStatusChanged
                    );
                    return;

                case "phone_otp":
                    await GetPhoneOtpAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true,
                        onStatusChanged
                    );
                    return;

                case "gmail":
                    await GetGmailAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true,
                        onStatusChanged
                    );
                    return;

                case "gmail_otp":
                    await GetGmailOtpAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true,
                        onStatusChanged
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

        public Task FetchProxyAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError = false
        ) => GetProxyAsync(deviceId, variables, node, notifyTelegramOnError);

        private async Task GetProxyAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest? node = null,
            bool notifyTelegramOnError = false
        )
        {
            ProxyNodeConfig? proxyConfig = node is null
                ? null
                : WorkflowNodeConfigParser.Parse<ProxyNodeConfigWrapper>(node)?.Proxy;
            bool recordHistory = proxyConfig?.ShouldCheckDuplicate(variables.GetValueOrDefault("runType")?.ToString()) == true;
            List<ProxyProvider> providers =
                await _providerConfigService
                    .GetEnabledProxyProvidersAsync();
            providers = RotateProviders(providers, deviceId, "proxy");

            (
                ProxyResult result,
                ProxyProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    ProviderApiKey providerApiKey =
                        ResolveProviderApiKey(
                            currentProvider,
                            deviceId
                        );

                    string url = BuildUrl(
                        currentProvider.BaseUrl,
                        currentProvider.GetProxyUrl,
                        providerApiKey.ApiKey,
                        serviceCode: null,
                        deviceId,
                        requestId: null,
                        variables
                    );

                    ProxyResult result =
                        await SendWithRetryAsync(
                            deviceId,
                            url,
                            currentProvider.GetProxyMethod,
                            BuildRequestValue(currentProvider.GetProxyBearerToken, providerApiKey.ApiKey, null, deviceId, null, variables),
                            BuildRequestValue(currentProvider.GetProxyHeaders, providerApiKey.ApiKey, null, deviceId, null, variables),
                            BuildRequestValue(currentProvider.GetProxyBody, providerApiKey.ApiKey, null, deviceId, null, variables),
                            currentProvider.GetProxyRetryPerProvider,
                            currentProvider.GetProxyDelaySeconds,
                            currentProvider.Name,
                            responseText =>
                            {
                                string proxy =
                                    ExtractRequiredText(
                                        responseText,
                                        currentProvider
                                            .ProxyResponsePath,
                                        "proxy"
                                    );

                                if (currentProvider.ProxyAuthenticationEnabled)
                                    proxy = currentProvider.ProxyFormat == "configured_credentials"
                                        ? ProxyFormatNormalizer.AddConfiguredCredentials(proxy,
                                            currentProvider.ProxyUsername, currentProvider.ProxyPassword)
                                        : ProxyFormatNormalizer.Normalize(proxy,
                                            currentProvider.ProxyFormat == "custom"
                                                ? currentProvider.ProxyCustomFormat
                                                : currentProvider.ProxyFormat);

                                return new ProxyResult
                                {
                                    Proxy = proxy,
                                    ProviderApiKey = providerApiKey,
                                    LocalPort = currentProvider.ProxyAuthenticationEnabled
                                        ? currentProvider.GetLocalPort(providerApiKey)
                                        : 0,
                                    BandwidthLimitMbps = currentProvider.ProxyBandwidthLimitMbps
                                };
                            },
                            recordHistory
                                ? fetched => ValidateFetchedProxyAsync(fetched.Proxy, ProxyHistoryService.Default,
                                    _workflowCancellationService.GetToken(deviceId), currentProvider.Name)
                                : null
                        );

                    ResetProviderFailure(deviceId, "proxy", currentProvider.Id, "proxy");
                    return result;
                },
                (currentProvider, error) => OnProviderFailedAsync(deviceId, "proxy", "proxy", currentProvider, error, providers.Count, variables)
            );

            variables["proxy"] =
                result.Proxy;

            if (result.LocalPort > 0)
            {
                variables["__proxyRelayPort"] = result.LocalPort;
                variables["__proxyRelaySource"] = result.Proxy;
                variables["__proxyRelayBandwidthLimitMbps"] = result.BandwidthLimitMbps;
                variables["__proxyRelayBandwidthGroup"] = provider.Id;
            }
            else
            {
                variables.Remove("__proxyRelayPort");
                variables.Remove("__proxyRelaySource");
                variables.Remove("__proxyRelayBandwidthLimitMbps");
                variables.Remove("__proxyRelayBandwidthGroup");
            }

            variables["proxyProviderId"] =
                provider.Id;

            variables["proxyProviderName"] =
                provider.Name;
            TrackProvider(variables, provider.Name);

            variables["proxyProviderApiKeyId"] =
                result.ProviderApiKey.Id;

            variables["proxyProviderApiKeyName"] =
                result.ProviderApiKey.Name;

        }

        internal static async Task ValidateFetchedProxyAsync(
            string proxy,
            ProxyHistoryService history,
            CancellationToken cancellationToken = default,
            string providerName = "")
        {
            if (!await history.TryAppendNewHostAsync(proxy, providerName, cancellationToken))
                throw new InvalidOperationException("Host proxy đã trùng với lần lấy trước trong lịch sử proxy");
        }

        private async Task GetPhoneAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError,
            Func<string, string?, Task>? onStatusChanged
        )
        {
            List<PhoneProvider> providers =
                await _providerConfigService
                    .GetEnabledPhoneProvidersAsync();
            providers = RotateProviders(providers, deviceId, "phone");

            (
                PhoneAccountResult result,
                PhoneProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string url = BuildUrl(
                        currentProvider.BaseUrl,
                        currentProvider.GetPhoneUrl,
                        currentProvider.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId: null,
                        variables
                    );

                    PhoneAccountResult result =
                        await SendWithRetryAsync(
                            deviceId,
                            url,
                            currentProvider.GetPhoneMethod,
                            BuildRequestValue(currentProvider.GetPhoneBearerToken, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, null, variables),
                            BuildRequestValue(currentProvider.GetPhoneHeaders, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, null, variables),
                            BuildRequestValue(currentProvider.GetPhoneBody, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, null, variables),
                            currentProvider.GetPhoneRetryPerProvider,
                            currentProvider.GetPhoneDelaySeconds,
                            currentProvider.Name,
                            responseText =>
                            {
                                string phone =
                                    ExtractRequiredText(
                                        responseText,
                                        currentProvider
                                            .PhoneResponsePath,
                                        "số điện thoại"
                                    );

                                if (phone.StartsWith('0'))
                                {
                                    phone = phone[1..];
                                }

                                string requestId =
                                    ExtractRequiredText(
                                        responseText,
                                        currentProvider
                                            .GetPhoneRequestIdResponsePath,
                                        "requestId"
                                    );

                                return new PhoneAccountResult
                                {
                                    Phone = phone,
                                    RequestId = requestId
                                };
                            },
                            waitStatus: "Lấy số điện thoại",
                            onStatusChanged: onStatusChanged
                        );

                    ResetProviderFailure(deviceId, "phone", currentProvider.Id, "number");
                    return result;
                },
                (currentProvider, error) => OnProviderFailedAsync(deviceId, "phone", "number", currentProvider, error, providers.Count, variables),
                continueAfterFailure: true
            );

            variables["account"] =
                result.Phone;

            variables["requestId"] =
                result.RequestId;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
            TrackProvider(variables, provider.Name);
        }

        private async Task GetPhoneOtpAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError,
            Func<string, string?, Task>? onStatusChanged
        )
        {
            string requestId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "requestId",
                    required: true
                );

            string providerId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "providerId",
                    required: true
                );

            List<PhoneProvider> providers =
                await _providerConfigService
                    .GetEnabledPhoneProvidersAsync();

            providers = PrioritizeProvider(
                providers,
                providerId
            );
            int phoneProviderCount = providers.Count;
            // The OTP request ID belongs to the provider that supplied the number.
            providers = providers.Where(provider => string.Equals(provider.Id, providerId, StringComparison.OrdinalIgnoreCase)).ToList();

            (
                OtpResult result,
                PhoneProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string url = BuildUrl(
                        currentProvider.BaseUrl,
                        currentProvider.GetOtpUrl,
                        currentProvider.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId,
                        variables
                    );

                    OtpResult result =
                        await SendWithRetryAsync(
                            deviceId,
                            url,
                            currentProvider.GetOtpMethod,
                            BuildRequestValue(currentProvider.GetOtpBearerToken, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, requestId, variables),
                            BuildRequestValue(currentProvider.GetOtpHeaders, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, requestId, variables),
                            BuildRequestValue(currentProvider.GetOtpBody, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, requestId, variables),
                            currentProvider.GetOtpRetryPerProvider,
                            currentProvider.GetOtpDelaySeconds,
                            currentProvider.Name,
                            responseText =>
                            {
                                string otp =
                                    ExtractRequiredText(
                                        responseText,
                                        currentProvider
                                            .OtpResponsePath,
                                        "OTP điện thoại"
                                    );

                                return new OtpResult
                                {
                                    Otp = otp
                                };
                            },
                            waitStatus: "Lấy OTP điện thoại",
                            onStatusChanged: onStatusChanged
                        );

                    ResetProviderFailure(deviceId, "phone", currentProvider.Id, "otp");
                    return result;
                },
                (currentProvider, error) => OnProviderFailedAsync(deviceId, "phone", "otp", currentProvider, error, phoneProviderCount, variables)
            );

            variables["otp"] =
                result.Otp;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
            TrackProvider(variables, provider.Name);
        }

        private async Task GetGmailAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError,
            Func<string, string?, Task>? onStatusChanged
        )
        {
            List<GmailProvider> providers =
                await _providerConfigService
                    .GetEnabledGmailProvidersAsync();

            providers = RotateProviders(providers, deviceId, "gmail");

            (
                GmailAccountResult result,
                GmailProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string url = BuildUrl(
                        currentProvider.BaseUrl,
                        currentProvider.GetAccountUrl,
                        currentProvider.ApiKey,
                        currentProvider.ServiceCode,
                        deviceId,
                        requestId: null,
                        variables
                    );

                    GmailAccountResult result =
                        await SendWithRetryAsync(
                            deviceId,
                            url,
                            currentProvider.GetAccountMethod,
                            BuildRequestValue(currentProvider.GetAccountBearerToken, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, null, variables),
                            BuildRequestValue(currentProvider.GetAccountHeaders, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, null, variables),
                            BuildRequestValue(currentProvider.GetAccountBody, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, null, variables),
                            currentProvider.GetAccountRetryPerProvider,
                            currentProvider.GetAccountDelaySeconds,
                            currentProvider.Name,
                            responseText =>
                            {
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
                                            .GetAccountRequestIdResponsePath,
                                        "requestId Gmail"
                                    );

                                (
                                    string email,
                                    _
                                ) = ParseGmailAccount(account);

                                return new GmailAccountResult
                                {
                                    Account = account,
                                    Email = email,
                                    RequestId = requestId
                                };
                            },
                            waitStatus: "Lấy tài khoản Gmail",
                            onStatusChanged: onStatusChanged
                        );

                    ResetProviderFailure(deviceId, "gmail", currentProvider.Id, "account");
                    return result;
                },
                (currentProvider, error) => OnProviderFailedAsync(deviceId, "gmail", "account", currentProvider, error, providers.Count, variables)
            );

            variables["account"] =
                string.IsNullOrWhiteSpace(result.Email)
                    ? result.Account
                    : result.Email;

            variables["requestId"] =
                result.RequestId;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
            TrackProvider(variables, provider.Name);
        }

        private async Task GetGmailOtpAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError,
            Func<string, string?, Task>? onStatusChanged
        )
        {
            string requestId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "requestId",
                    required: true
                );

            string providerId =
                WorkflowVariableHelper.GetText(
                    variables,
                    "providerId",
                    required: true
                );

            List<GmailProvider> providers =
                await _providerConfigService
                    .GetEnabledGmailProvidersAsync();
            int gmailProviderCount = providers.Count;

            GmailProvider? accountProvider =
                providers.FirstOrDefault(
                    provider =>
                        string.Equals(
                            provider.Id,
                            providerId.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        )
                );

            if (accountProvider == null)
            {
                throw new Exception(
                    $"Provider Gmail {providerId} đã cấp account không tồn tại hoặc đang tắt"
                );
            }

            // OTP phải được lấy từ đúng provider đã cấp account/requestId.
            // Chỉ node lấy account mới được phép chuyển sang provider khác.
            providers = new List<GmailProvider> { accountProvider };

            OtpResult result;
            GmailProvider provider;

            (result, provider) = await ExecuteProvidersAsync(
                    providers,
                    async currentProvider =>
                    {
                        string url = BuildUrl(
                            currentProvider.BaseUrl,
                            currentProvider.GetOtpUrl,
                            currentProvider.ApiKey,
                            currentProvider.ServiceCode,
                            deviceId,
                            requestId,
                            variables
                        );

                        OtpResult otpResult =
                            await SendWithRetryAsync(
                                deviceId,
                                url,
                                currentProvider.GetOtpMethod,
                                BuildRequestValue(currentProvider.GetOtpBearerToken, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, requestId, variables),
                                BuildRequestValue(currentProvider.GetOtpHeaders, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, requestId, variables),
                                BuildRequestValue(currentProvider.GetOtpBody, currentProvider.ApiKey, currentProvider.ServiceCode, deviceId, requestId, variables),
                                currentProvider.GetOtpRetryPerProvider,
                                currentProvider.GetOtpDelaySeconds,
                                currentProvider.Name,
                                responseText =>
                                {
                                    string otp =
                                        ExtractRequiredText(
                                            responseText,
                                            currentProvider
                                                .OtpResponsePath,
                                            "OTP Gmail"
                                        );

                                    return new OtpResult
                                    {
                                        Otp = otp
                                    };
                                },
                                waitStatus: "Lấy OTP Gmail",
                                onStatusChanged: onStatusChanged
                            );

                        return otpResult;
                    },
                    (currentProvider, error) => OnProviderFailedAsync(deviceId, "gmail", "otp", currentProvider, error, gmailProviderCount, variables)
                );

            ResetProviderFailure(deviceId, "gmail", accountProvider.Id, "otp");

            variables["otp"] =
                result.Otp;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
            TrackProvider(variables, provider.Name);
        }


        private static string BuildFailureKey(string deviceId, string type, string providerId, string api) =>
            $"{deviceId}\u001f{type}\u001f{providerId}\u001f{api}";

        private void ResetProviderFailure(string deviceId, string type, string providerId, string api) =>
            _failedProviderCalls.TryRemove(BuildFailureKey(deviceId, type, providerId, api), out _);

        private List<TProvider> RotateProviders<TProvider>(List<TProvider> providers, string deviceId, string type)
            where TProvider : BaseProvider
        {
            if (providers.Count < 2) return providers;
            TProvider? providerToRotate = providers.FirstOrDefault(provider =>
                _providersToRotate.TryRemove(BuildFailureKey(deviceId, type, provider.Id, "rotation"), out _));
            return providerToRotate == null ? providers :
                providers.Where(provider => !string.Equals(provider.Id, providerToRotate.Id, StringComparison.OrdinalIgnoreCase))
                    .Append(providerToRotate).ToList();
        }

        private async Task<bool> OnProviderFailedAsync(
            string deviceId, string type, string api, BaseProvider provider, Exception error,
            int providerCount, Dictionary<string, object?> variables)
        {
            int failures = _failedProviderCalls.AddOrUpdate(
                BuildFailureKey(deviceId, type, provider.Id, api), 1, (_, count) => count + 1);
            int threshold = Math.Max(1, provider.FailedCallsBeforeSwitch);
            if (failures < threshold || !provider.SwitchProviderWhenFailed || providerCount < 2)
                return false;

            _failedProviderCalls.TryRemove(BuildFailureKey(deviceId, type, provider.Id, api), out _);
            _providersToRotate[BuildFailureKey(deviceId, type, provider.Id, "rotation")] = 1;
            try
            {
                await _telegramNotificationService.SendProviderSwitchAsync(deviceId, type, api,
                    provider.Name, failures, error, variables,
                    _workflowCancellationService.GetToken(deviceId));
            }
            catch (Exception exception) when (
                WorkflowCancellationPolicy.ShouldPropagate(
                    exception,
                    _workflowCancellationService.GetToken(deviceId)))
            {
                throw;
            }
            catch { /* Telegram failures must not hide the provider error. */ }
            return api != "otp";
        }

        private static ProviderApiKey ResolveProviderApiKey(
            ProxyProvider provider,
            string deviceId
        )
        {
            provider.ApiKeys ??=
                new List<ProviderApiKey>();

            ProviderApiKey? deviceApiKey =
                provider.ApiKeys.FirstOrDefault(
                    item =>
                        string.Equals(
                            item.DeviceId,
                            deviceId.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        )
                );

            if (deviceApiKey == null)
            {
                throw new Exception(
                    $"Thiết bị {deviceId} chưa có API key trong Provider {provider.Name}"
                );
            }

            return deviceApiKey;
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

        internal static async Task<(TResult Result, TProvider Provider)>
            ExecuteProvidersAsync<TProvider, TResult>(
                List<TProvider> providers,
                Func<TProvider, Task<TResult>> action,
                Func<TProvider, Exception, Task<bool>> onProviderFailed,
                bool continueAfterFailure = false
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
                    TResult result = await action(provider);

                    return (result, provider);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    errors.Add($"{provider.Name}: {ex.Message}");

                    bool shouldContinue = await onProviderFailed(provider, ex);
                    if (!shouldContinue && !continueAfterFailure)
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

        private async Task<TResult> SendWithRetryAsync<TResult>(
            string deviceId,
            string url,
            string method,
            string bearerToken,
            string headersJson,
            string body,
            int retryCount,
            int delaySeconds,
            string providerName,
            Func<string, TResult> parseResponse,
            Func<TResult, Task>? validateResponse = null,
            string? waitStatus = null,
            Func<string, string?, Task>? onStatusChanged = null
        )
        {
            CancellationToken cancellationToken =
                _workflowCancellationService.GetToken(deviceId);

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
                cancellationToken.ThrowIfCancellationRequested();
                if (waitStatus != null && onStatusChanged != null)
                    await StatusNotifier.NotifyAsync(onStatusChanged,
                        FormatRetryStatus(waitStatus, attempt, safeRetryCount));

                try
                {
                    using HttpRequestMessage request = new(
                        new HttpMethod(method),
                        url
                    );

                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    }

                    if (!string.IsNullOrWhiteSpace(bearerToken))
                    {
                        string token = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                            ? bearerToken[7..].Trim()
                            : bearerToken.Trim();
                        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    }

                    if (!string.IsNullOrWhiteSpace(headersJson))
                    {
                        Dictionary<string, JsonElement>? headers = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(headersJson);
                        foreach ((string name, JsonElement value) in headers ?? new())
                        {
                            string headerValue = value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.ToString();
                            if (!request.Headers.TryAddWithoutValidation(name, headerValue))
                            {
                                request.Content ??= new StringContent(string.Empty);
                                request.Content.Headers.Remove(name);
                                request.Content.Headers.TryAddWithoutValidation(name, headerValue);
                            }
                        }
                    }
                    using HttpResponseMessage response =
                        await HttpClient.SendAsync(request, cancellationToken);

                    string responseText =
                        await response.Content
                            .ReadAsStringAsync(cancellationToken);

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception(
                            $"HTTP {(int)response.StatusCode}: {responseText}"
                        );
                    }

                    TResult parsedResult = parseResponse(responseText);
                    if (validateResponse != null)
                        await validateResponse(parsedResult);
                    return parsedResult;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    lastException = ex;

                    if (
                        attempt < safeRetryCount &&
                        safeDelaySeconds > 0
                    )
                    {
                        if (waitStatus != null && onStatusChanged != null)
                        {
                            await WaitWithCountdownAsync(safeDelaySeconds, waitStatus,
                                attempt, safeRetryCount, onStatusChanged, cancellationToken);
                        }
                        else
                        {
                            await Task.Delay(TimeSpan.FromSeconds(safeDelaySeconds), cancellationToken);
                        }
                    }
                }
            }

            throw new Exception(
                $"Provider {providerName} thất bại sau " +
                $"{safeRetryCount} lần: {lastException?.Message}"
            );
        }

        internal static async Task WaitWithCountdownAsync(int seconds, string waitStatus,
            int attempt, int totalAttempts, Func<string, string?, Task> onStatusChanged,
            CancellationToken cancellationToken)
        {
            for (int remaining = seconds; remaining > 0; remaining--)
            {
                await StatusNotifier.NotifyAsync(onStatusChanged,
                    $"{waitStatus} - chờ {remaining}s ({attempt}/{totalAttempts})");
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }

        internal static string FormatRetryStatus(string waitStatus, int attempt, int totalAttempts) =>
            $"{waitStatus} ({attempt}/{totalAttempts})";

        private static string BuildUrl(
            string? baseUrl,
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

            string resolvedEndpoint = url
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

            return ProviderUrlResolver.Resolve(
                baseUrl,
                resolvedEndpoint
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

            string extractedValue =
                value?.ToString()?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(extractedValue))
            {
                throw new Exception(
                    $"Không tìm thấy {title} tại path: {responsePath}"
                );
            }

            return extractedValue;
        }

        private static string BuildRequestValue(
            string? template,
            string? apiKey,
            string? serviceCode,
            string deviceId,
            string? requestId,
            IReadOnlyDictionary<string, object?> variables
        )
        {
            return WorkflowVariableHelper.ReplaceVariables(template, variables)
                .Replace("{{apiKey}}", apiKey ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("{{serviceCode}}", serviceCode ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("{{deviceId}}", deviceId, StringComparison.OrdinalIgnoreCase)
                .Replace("{{requestId}}", requestId ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                .Trim();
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

            public int LocalPort { get; init; }
            public int BandwidthLimitMbps { get; init; }
        }

        private sealed class PhoneAccountResult
        {
            public string Phone { get; init; } =
                string.Empty;

            public string RequestId { get; init; } =
                string.Empty;

        }

        private sealed class GmailAccountResult
        {
            public string Account { get; init; } =
                string.Empty;

            public string Email { get; init; } =
                string.Empty;

            public string RequestId { get; init; } =
                string.Empty;

        }

        private sealed class OtpResult
        {
            public string Otp { get; init; } =
                string.Empty;

        }
    }
}
