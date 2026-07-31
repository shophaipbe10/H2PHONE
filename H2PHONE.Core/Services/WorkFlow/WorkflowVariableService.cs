using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Core.Models.Proxy;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.ProviderConfig;
using H2PHONE.Core.Services.Proxy;
using H2PHONE.Core.Services.Notifications;
using H2PHONE.Core.Services.WorkFlow.Helpers;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class WorkflowVariableService
    {
        private static readonly HttpClient HttpClient = new();
        private readonly ConcurrentDictionary<string, int> _gmailOtpFailedCycles =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly ProviderConfigService _providerConfigService;
        private readonly ProxyService _proxyService;
        private readonly TelegramNotificationService _telegramNotificationService;
        private readonly WorkflowCancellationService _workflowCancellationService;

        public WorkflowVariableService(
            ProviderConfigService providerConfigService,
            ProxyService proxyService,
            TelegramNotificationService telegramNotificationService,
            WorkflowCancellationService workflowCancellationService
        )
        {
            _providerConfigService = providerConfigService;
            _proxyService = proxyService;
            _telegramNotificationService = telegramNotificationService;
            _workflowCancellationService = workflowCancellationService;
        }

        public async Task GetVariableAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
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
                case "proxy":
                    await GetProxyAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true
                    );
                    return;

                case "phone":
                    await GetPhoneAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true
                    );
                    return;

                case "phone_otp":
                    await GetPhoneOtpAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true
                    );
                    return;

                case "gmail":
                    await GetGmailAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true
                    );
                    return;

                case "gmail_otp":
                    await GetGmailOtpAsync(
                        deviceId,
                        variables,
                        node,
                        configWrapper?.NotifyTelegramOnError == true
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
            Dictionary<string, object?> variables,
            WorkflowNodeRequest? node = null,
            bool notifyTelegramOnError = false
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
                await _providerConfigService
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

                                return new ProxyResult
                                {
                                    Proxy = proxy,
                                    ProviderApiKey = providerApiKey
                                };
                            }
                        );

                    return result;
                },
                (provider, exception) => NotifyProviderFailureAsync(deviceId, node, provider, exception, variables, notifyTelegramOnError)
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
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError
        )
        {
            List<PhoneProvider> providers =
                await _providerConfigService
                    .GetEnabledPhoneProvidersAsync();

            (
                PhoneAccountResult result,
                PhoneProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string url = BuildUrl(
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
                            }
                        );

                    return result;
                },
                (provider, exception) => NotifyProviderFailureAsync(deviceId, node, provider, exception, variables, notifyTelegramOnError)
            );

            variables["account"] =
                result.Phone;

            variables["requestId"] =
                result.RequestId;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
        }

        private async Task GetPhoneOtpAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError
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
                    "providerId"
                );

            List<PhoneProvider> providers =
                await _providerConfigService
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
                    string url = BuildUrl(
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
                            }
                        );

                    return result;
                },
                (provider, exception) => NotifyProviderFailureAsync(deviceId, node, provider, exception, variables, notifyTelegramOnError)
            );

            variables["otp"] =
                result.Otp;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
        }

        private async Task GetGmailAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError
        )
        {
            List<GmailProvider> providers =
                await _providerConfigService
                    .GetEnabledGmailProvidersAsync();

            GmailProvider? providerToSwitch = providers.FirstOrDefault(provider =>
                _gmailOtpFailedCycles.TryGetValue(
                    BuildGmailOtpFailureKey(deviceId, provider.Id),
                    out int failedCycles
                ) &&
                failedCycles >= Math.Max(1, provider.GetOtpFailedCyclesBeforeSwitch)
            );

            if (providerToSwitch != null && providers.Count > 1)
            {
                _gmailOtpFailedCycles.TryRemove(
                    BuildGmailOtpFailureKey(deviceId, providerToSwitch.Id),
                    out _
                );

                providers = providers
                    .Where(provider =>
                        !string.Equals(
                            provider.Id,
                            providerToSwitch.Id,
                            StringComparison.OrdinalIgnoreCase
                        ))
                    .Concat(providers.Where(provider =>
                        string.Equals(
                            provider.Id,
                            providerToSwitch.Id,
                            StringComparison.OrdinalIgnoreCase
                        )))
                    .ToList();
            }

            (
                GmailAccountResult result,
                GmailProvider provider
            ) = await ExecuteProvidersAsync(
                providers,
                async currentProvider =>
                {
                    string url = BuildUrl(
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
                            }
                        );

                    return result;
                },
                (provider, exception) => NotifyProviderFailureAsync(deviceId, node, provider, exception, variables, notifyTelegramOnError)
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
        }

        private async Task GetGmailOtpAsync(
            string deviceId,
            Dictionary<string, object?> variables,
            WorkflowNodeRequest node,
            bool notifyTelegramOnError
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

            try
            {
                (result, provider) = await ExecuteProvidersAsync(
                    providers,
                    async currentProvider =>
                    {
                        string url = BuildUrl(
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
                                }
                            );

                        return otpResult;
                    },
                    (failedProvider, exception) => NotifyProviderFailureAsync(deviceId, node, failedProvider, exception, variables, notifyTelegramOnError)
                );
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                _gmailOtpFailedCycles.AddOrUpdate(
                    BuildGmailOtpFailureKey(deviceId, accountProvider.Id),
                    1,
                    (_, failedCycles) => failedCycles + 1
                );
                throw;
            }

            _gmailOtpFailedCycles.TryRemove(
                BuildGmailOtpFailureKey(deviceId, accountProvider.Id),
                out _
            );

            variables["otp"] =
                result.Otp;

            variables["providerId"] =
                provider.Id;

            variables["providerName"] =
                provider.Name;
        }


        private static string BuildGmailOtpFailureKey(
            string deviceId,
            string providerId
        ) => $"{deviceId}\u001f{providerId}";

        private static ProviderApiKey ResolveProviderApiKey(
            ProxyProvider provider,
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
                Func<TProvider, Task<TResult>> action,
                Func<TProvider, Exception, Task> onProviderFailed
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

                    await onProviderFailed(provider, ex);

                    if (!provider.SwitchProviderWhenFailed)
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

        private async Task NotifyProviderFailureAsync<TProvider>(
            string deviceId,
            WorkflowNodeRequest? node,
            TProvider provider,
            Exception exception,
            IReadOnlyDictionary<string, object?> variables,
            bool notifyTelegramOnError
        ) where TProvider : BaseProvider
        {
            CancellationToken cancellationToken =
                _workflowCancellationService.GetToken(deviceId);

            cancellationToken.ThrowIfCancellationRequested();

            if (!notifyTelegramOnError || node == null)
            {
                return;
            }

            try
            {
                await _telegramNotificationService.SendProviderErrorAsync(
                    deviceId,
                    node,
                    provider.Name,
                    exception,
                    variables,
                    cancellationToken
                );
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Telegram failure must not prevent switching to the next provider.
            }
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
            Func<string, TResult> parseResponse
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

                    return parseResponse(responseText);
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
                        await Task.Delay(
                            TimeSpan.FromSeconds(
                                safeDelaySeconds
                            ),
                            cancellationToken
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
