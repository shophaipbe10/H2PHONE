using H2.Server.Android.Models.Devices;
using H2.Server.Android.Models.Workflow;
using H2.Server.Android.Requests.Devices;
using H2.Server.Android.Requests.Workflow;
using H2.Server.Android.Services.Adb;
using H2.Server.Android.Services.Devices;
using H2.Server.Android.Services.RandomInfo;
using H2.Server.Android.Services.Network;
using H2.Server.Android.Services.Proxy;
using H2.Server.Android.Services.Notifications;
using H2.Server.Android.Services.Workflow.Helpers;
using H2.Server.Android.Helpers;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Constants = H2.Server.Android.Enums.Constants;

namespace H2.Server.Android.Services.Workflow
{
    public sealed class WorkflowNodeExecutor
    {
        private static readonly HttpClient HttpClient = new();
        private static readonly string[] ProxyConnectivityEndpoints =
        {
            Constants.URL_CHECK_PROXY.URL_CHECK_IPv4v6_API64,
            Constants.URL_CHECK_PROXY.URL_CHECK_IPv4v6_IFCONFIG,
            Constants.URL_CHECK_PROXY.URL_CHECK_IPv4v6
        };

        private readonly DeviceConfigService _deviceConfigService;
        private readonly WorkflowVariableService _workflowVariableService;
        private readonly LinkQuotaService _linkQuotaService;
        private readonly WifiInternetWatchdog _wifiInternetWatchdog;
        private readonly TelegramNotificationService _telegramNotificationService;
        private readonly ConditionalWeakTable<
            Dictionary<string, object?>,
            WifiReconnectContextHolder
        > _wifiReconnectContexts = new();

        public WorkflowNodeExecutor(
            DeviceConfigService deviceConfigService,
            WorkflowVariableService workflowVariableService,
            LinkQuotaService linkQuotaService,
            WifiInternetWatchdog wifiInternetWatchdog,
            TelegramNotificationService telegramNotificationService
        )
        {
            _deviceConfigService = deviceConfigService;
            _workflowVariableService = workflowVariableService;
            _linkQuotaService = linkQuotaService;
            _wifiInternetWatchdog = wifiInternetWatchdog;
            _telegramNotificationService = telegramNotificationService;
        }

        public async Task ExecuteAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Func<
                string,
                RandomDeviceRequest,
                Task<DeviceModel?>
            > randomDeviceInfoAsync,
            Func<
                string,
                DeviceModel,
                bool,
                Task
            > changeDeviceInfoAsync,
            Action<string>? onWarning = null,
            Func<string, string?, Task>? onStatusChanged = null,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!string.Equals(node.Type, "change_phone", StringComparison.OrdinalIgnoreCase))
            {
                await RebootRecoveryDeviceAsync(
                    deviceId,
                    onStatusChanged,
                    cancellationToken
                );
            }

            switch (node.Type)
            {
                case "start":
                case "end":
                    return;

                case "start_app":
                    RunStartAppNode(
                        deviceId,
                        node
                    );
                    return;

                case "open_web":
                    await RunOpenWebNodeAsync(
                        deviceId,
                        node,
                        variables
                    );
                    return;

                case "install_app":
                    RunInstallAppNode(
                        deviceId,
                        node,
                        variables
                    );
                    return;

                case "check_apk_download":
                    RunCheckApkDownloadNode(deviceId, node, variables);
                    return;

                case "touch":
                    RunTouchNode(
                        deviceId,
                        node
                    );
                    return;

                case "click_element":
                    await RunClickElementNodeAsync(
                        deviceId,
                        node,
                        cancellationToken
                    );
                    return;

                case "captcha":
                    await RunCaptchaNodeAsync(
                        deviceId,
                        node,
                        variables,
                        onWarning,
                        onStatusChanged,
                        cancellationToken
                    );
                    return;

                case "save_data":
                    await RunSaveDataNodeAsync(deviceId, node, variables).WaitAsync(cancellationToken);
                    return;

                case "extract_element":
                    await RunExtractElementNodeAsync(
                        deviceId,
                        node,
                        variables,
                        cancellationToken
                    );
                    return;

                case "check_invite_code":
                    await RunCheckInviteCodeNodeAsync(deviceId, node, variables, cancellationToken);
                    return;

                case "type_text":
                    RunTypeTextNode(
                        deviceId,
                        node,
                        variables
                    );
                    return;

                case "swipe":
                    RunSwipeNode(
                        deviceId,
                        node
                    );
                    return;

                case "press_key":
                    RunPressKeyNode(
                        deviceId,
                        node
                    );
                    return;

                case "shell":
                    RunShellNode(
                        deviceId,
                        node,
                        variables
                    );
                    return;

                case "change_phone":
                    await RunChangePhoneNodeAsync(
                        deviceId,
                        node,
                        randomDeviceInfoAsync,
                        changeDeviceInfoAsync
                    ).WaitAsync(cancellationToken);
                    return;

                case "get_variable":
                    await _workflowVariableService.GetVariableAsync(deviceId, node, variables, onStatusChanged).WaitAsync(cancellationToken);
                    return;

                case "proxy":
                    ProxyNodeConfig? proxyConfig = WorkflowNodeConfigParser.Parse<ProxyNodeConfigWrapper>(node)?.Proxy;
                    bool notifyProxyError = WorkflowNodeConfigParser.Parse<NodeBaseConfig>(node)?.NotifyTelegramOnError == true;
                    if (string.Equals(proxyConfig?.Action, "get", StringComparison.OrdinalIgnoreCase))
                    {
                        await _workflowVariableService.FetchProxyAsync(deviceId, variables, node, notifyProxyError)
                            .WaitAsync(cancellationToken);
                    }
                    else if (string.Equals(proxyConfig?.Action, "get_and_set", StringComparison.OrdinalIgnoreCase))
                    {
                        await _workflowVariableService.FetchProxyAsync(deviceId, variables, node, notifyProxyError)
                            .WaitAsync(cancellationToken);
                        await RunAttachProxyNodeAsync(deviceId, node, variables, onStatusChanged, cancellationToken);
                    }
                    else if (string.Equals(proxyConfig?.Action, "set", StringComparison.OrdinalIgnoreCase))
                    {
                        await RunAttachProxyNodeAsync(deviceId, node, variables, onStatusChanged, cancellationToken);
                    }
                    else throw new InvalidOperationException("Node Proxy cần chọn Lấy, Gắn hoặc Lấy và gắn");
                    return;

                case "connect_wifi":
                    await RunConnectWifiNodeAsync(
                        deviceId,
                        node,
                        variables,
                        onWarning,
                        onStatusChanged,
                        cancellationToken
                    );
                    return;

                case "api_request":
                    await RunApiRequestNodeAsync(
                        node,
                        variables,
                        cancellationToken
                    );
                    return;

                case "set_variable":
                    RunSetVariableNode(
                        node,
                        variables
                    );
                    return;

                case "random_text":
                    RunRandomTextNode(
                        node,
                        variables
                    );
                    return;

                default:
                    throw new Exception(
                        $"Node type chưa xử lý: {node.Type}"
                    );
            }
        }

        private static async Task RebootRecoveryDeviceAsync(
            string deviceId,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            if (!AdbService.IsDeviceInRecovery(deviceId))
            {
                return;
            }

            await StatusNotifier.NotifyAsync(
                onStatusChanged,
                "Thiết bị đang ở Recovery, đang khởi động lại Android"
            );
            AdbService.RestartDevice(deviceId);

            while (!AdbService.IsBootCompleted(deviceId) &&
                !AdbService.IsBootAnimationStopped(deviceId))
            {
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }

            await StatusNotifier.NotifyAsync(
                onStatusChanged,
                "Thiết bị đã khởi động lại Android, tiếp tục chạy node"
            );
        }

        private static void RunStartAppNode(
            string deviceId,
            WorkflowNodeRequest node
        )
        {
            StartAppConfig? config =
                WorkflowNodeConfigParser
                    .Parse<StartAppConfig>(node);

            string packageName =
                config?.PackageName?.Trim()
                ?? string.Empty;

            string activityName =
                config?.ActivityName?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(packageName))
            {
                throw new Exception(
                    "Start App thiếu Package Name"
                );
            }

            AdbService.StartApp(
                deviceId,
                packageName,
                activityName
            );
        }


        private async Task RunOpenWebNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            OpenWebConfig? config =
                WorkflowNodeConfigParser
                    .Parse<OpenWebConfigWrapper>(node)?
                    .OpenWeb;


            string url =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        config?.Url,
                        variables
                    )
                    .Trim();

            if (string.IsNullOrWhiteSpace(url))
            {
                throw new Exception(
                    "Mở link thiếu URL"
                );
            }

            if (
                !Uri.TryCreate(
                    url,
                    UriKind.Absolute,
                    out Uri? uri
                ) ||
                (
                    uri.Scheme != Uri.UriSchemeHttp &&
                    uri.Scheme != Uri.UriSchemeHttps
                )
            )
            {
                throw new Exception(
                    $"Link không hợp lệ: {url}"
                );
            }

            if (
                url.Contains('"') ||
                url.Contains('|') ||
                url.Contains('<') ||
                url.Contains('>') ||
                url.Contains('^')
            )
            {
                throw new Exception(
                    "Link chứa ký tự không hợp lệ"
                );
            }

            AdbService.OpenLink(
                url,
                deviceId
            );

            variables["lastOpenWebUrl"] =
                url;

            variables["lastOpenWebOutput"] =
                "Đã gửi Android VIEW intent";
        }

        private static void RunInstallAppNode(
       string deviceId,
       WorkflowNodeRequest node,
       Dictionary<string, object?> variables
   )
        {
            InstallAppConfig? config =
                WorkflowNodeConfigParser
                    .Parse<InstallAppConfigWrapper>(node)?
                    .InstallApp;

            string rawApkPath =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        config?.ApkPath,
                        variables
                    )
                    .Trim()
                    .Trim('"');

            if (string.IsNullOrWhiteSpace(rawApkPath))
            {
                throw new Exception(
                    "Cài ứng dụng thiếu tên file APK"
                );
            }

            string apkPath;

            try
            {
                apkPath =
                    Path.GetFullPath(Path.IsPathFullyQualified(rawApkPath)
                        ? rawApkPath
                        : Path.Combine(AppContext.BaseDirectory, "APK", rawApkPath));
            }
            catch (Exception exception)
            {
                throw new Exception(
                    $"Đường dẫn APK không hợp lệ: {rawApkPath}",
                    exception
                );
            }

            if (
                !apkPath.EndsWith(
                    ".apk",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                throw new Exception(
                    $"File không phải APK: {apkPath}"
                );
            }

            if (!File.Exists(apkPath))
            {
                throw new FileNotFoundException(
                    $"Không tìm thấy APK: {apkPath}",
                    apkPath
                );
            }

            bool isSuccess =
                AdbService.InstallApk(
                    apkPath,
                    deviceId
                );

            if (!isSuccess)
            {
                throw new Exception(
                    $"Cài ứng dụng thất bại: {apkPath}"
                );
            }

            variables["lastInstalledApk"] =
                apkPath;

            variables["lastInstallSuccess"] =
                true;
        }
        private static void RunTouchNode(
            string deviceId,
            WorkflowNodeRequest node
        )
        {
            TouchConfig? config =
                WorkflowNodeConfigParser
                    .Parse<TouchConfig>(node);

            if (config == null)
            {
                throw new Exception(
                    "Touch thiếu config"
                );
            }

            AdbService.Tap(
                deviceId,
                config.X,
                config.Y
            );
        }

        private static async Task RunClickElementNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            CancellationToken cancellationToken
        )
        {
            ClickElementConfig? config =
                WorkflowNodeConfigParser
                    .Parse<ClickElementConfig>(node);

            if (config == null)
            {
                throw new Exception(
                    "Click Element thiếu config"
                );
            }

            string by =
                config.By?.Trim()
                ?? string.Empty;

            string value =
                config.Value?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(by))
            {
                throw new Exception(
                    "Click Element thiếu by"
                );
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new Exception(
                    "Click Element thiếu value"
                );
            }

            bool retryElementLookup = by.Equals("text", StringComparison.OrdinalIgnoreCase) ||
                by.Equals("textContains", StringComparison.OrdinalIgnoreCase) ||
                by.Equals("resourceId", StringComparison.OrdinalIgnoreCase) ||
                by.Equals("resourceIdContains", StringComparison.OrdinalIgnoreCase);
            ElementBounds? bounds = null;
            for (int attempt = 0; attempt < (retryElementLookup ? 2 : 1); attempt++)
            {
                try
                {
                    bounds = await WorkflowElementHelper.FindElementAsync(
                        deviceId,
                        by,
                        value,
                        config.TimeoutSeconds,
                        config.AutoScroll,
                        config.MaxScrollAttempts,
                        cancellationToken
                    );
                }
                catch (Exception ex) when (retryElementLookup && attempt == 0 &&
                    (ex is InvalidOperationException or TimeoutException))
                {
                    // Giao diện có thể chưa cung cấp hierarchy ở lần đọc đầu.
                }

                if (bounds != null) break;
                if (attempt == 0 && retryElementLookup)
                    await Task.Delay(500, cancellationToken);
            }

            if (bounds == null)
            {
                throw new Exception(
                    $"Không tìm thấy element: {by}={value}"
                );
            }

            AdbService.ShellNoReturn(
                deviceId,
                $"input tap {bounds.CenterX} {bounds.CenterY}"
            );

            await Task.Delay(500, cancellationToken);
        }

        private static void RunTypeTextNode(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            TypeTextConfig? config =
                WorkflowNodeConfigParser
                    .Parse<TypeTextConfig>(node);

            string inputText =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        config?.Text,
                        variables
                    );

            if (string.IsNullOrWhiteSpace(inputText))
            {
                return;
            }

            AdbService.TypeText(
                deviceId,
                inputText
            );
        }


        public Task ReleaseLinkQuotaReservationAsync(Dictionary<string, object?> variables)
        {
            variables.TryGetValue("linkQuotaToken", out object? token);
            return _linkQuotaService.ReleaseAsync(token?.ToString());
        }

        private async Task RunSaveDataNodeAsync(string deviceId, WorkflowNodeRequest node, Dictionary<string, object?> variables)
        {
            SaveDataConfig? config = WorkflowNodeConfigParser
                .Parse<SaveDataConfigWrapper>(node)?.SaveData;
            string variableName = config?.VariableName?.Trim() ?? "data";
            string data = variables.TryGetValue(variableName, out object? value) ? value?.ToString()?.Trim() ?? string.Empty : string.Empty;
            string account = WorkflowVariableHelper.GetText(variables, "account").Trim();
            string password = WorkflowVariableHelper.GetText(variables, "password").Trim();
            string token = variables.TryGetValue("linkQuotaToken", out object? tokenValue) ? tokenValue?.ToString() ?? string.Empty : string.Empty;
            string code = WorkflowVariableHelper.GetText(variables, "code").Trim();
            string fallbackMarker = $"__fallbackValue:{variableName}";
            bool usedFallback = variables.TryGetValue(fallbackMarker, out object? fallbackValue) && fallbackValue is true;
            if (string.IsNullOrWhiteSpace(data)) throw new Exception($"Biến {{{{{variableName}}}}} chưa có dữ liệu");

            if (string.IsNullOrWhiteSpace(token))
            {
                variables["activitySourceDate"] = await _linkQuotaService.CommitStandaloneAsync(
                    code,
                    data,
                    deviceId,
                    account,
                    password,
                    usedFallback
                );
            }
            else
            {
                variables["linkQuotaCurrent"] = await _linkQuotaService.CommitAsync(
                    token,
                    data,
                    deviceId,
                    account,
                    password,
                    usedFallback
                );
            }

            variables.Remove("linkQuotaToken");
            variables.Remove(fallbackMarker);
            variables["savedData"] = data;
        }

        private async Task RunCheckInviteCodeNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            CancellationToken cancellationToken
        )
        {
            CheckInviteCodeConfig? config = WorkflowNodeConfigParser.Parse<CheckInviteCodeConfig>(node);
            string by = config?.By?.Trim() ?? string.Empty;
            string value = config?.Value?.Trim() ?? string.Empty;
            string expectedCodeTemplate = config?.ExpectedCode?.Trim() ?? string.Empty;
            string expectedCode = WorkflowVariableHelper.ReplaceVariables(expectedCodeTemplate, variables).Trim();

            if (string.IsNullOrWhiteSpace(by) || string.IsNullOrWhiteSpace(value))
                throw new Exception("Kiểm tra mã mời thiếu cách tìm hoặc giá trị phần tử");
            if (string.IsNullOrWhiteSpace(expectedCode) || expectedCode.Contains("{{", StringComparison.Ordinal))
                throw new Exception("Kiểm tra mã mời thiếu code cần so sánh");

            double timeoutSeconds = config?.TimeoutSeconds ?? 5;
            string? text = await WorkflowElementHelper.FindElementTextAsync(
                deviceId, by, value, timeoutSeconds, cancellationToken, maxScrollAttempts: config?.ScrollAttempts ?? 1);
            if (text == null)
                throw new Exception($"Không tìm thấy phần tử Mã mời: {by}={value}");

            string? displayedCode = InviteCodeTextParser.Extract(text);
            if (displayedCode == null)
                throw new Exception($"Không đọc được mã mời từ: {text}");
            if (!string.Equals(displayedCode, expectedCode, StringComparison.OrdinalIgnoreCase))
                throw new Exception($"CODE trên app ({displayedCode}) khác CODE đang chạy ({expectedCode})");
        }

        private static async Task RunExtractElementNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            CancellationToken cancellationToken
        )
        {
            ExtractElementConfig? config =
                WorkflowNodeConfigParser.Parse<ExtractElementConfig>(node);

            if (config == null)
            {
                throw new Exception("Lấy dữ liệu element thiếu config");
            }

            string by = config.By?.Trim() ?? string.Empty;
            string value = WorkflowVariableHelper.ReplaceVariables(config.Value, variables).Trim();
            string saveAs = config.SaveAs?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(by) || string.IsNullOrWhiteSpace(value))
            {
                throw new Exception("Lấy dữ liệu element thiếu Find By hoặc Value");
            }

            if (string.IsNullOrWhiteSpace(saveAs))
            {
                throw new Exception("Lấy dữ liệu element thiếu tên biến lưu");
            }

            string? elementText = await WorkflowElementHelper.FindElementTextAsync(
                deviceId,
                by,
                value,
                config.TimeoutSeconds,
                cancellationToken
            );

            if (elementText == null)
            {
                if (!string.IsNullOrWhiteSpace(config.FallbackValue))
                {
                    string fallbackValue = WorkflowVariableHelper.ReplaceVariables(
                        config.FallbackValue,
                        variables
                    );
                    variables[saveAs] = fallbackValue;
                    variables["lastExtractedText"] = fallbackValue;
                    variables[$"__fallbackValue:{saveAs}"] = true;
                    return;
                }

                throw new Exception($"Không tìm thấy element: {by}={value}");
            }

            string regex = string.IsNullOrWhiteSpace(config.Regex)
                ? BuildExtractionRegex(config.SampleInput, config.SampleOutput)
                : config.Regex.Trim();

            string extracted = elementText;
            if (!string.IsNullOrWhiteSpace(regex))
            {
                // Workflow cũ có thể đã lưu nhóm lazy ở cuối regex. Không có hậu tố
                // làm điểm dừng thì (.+?) chỉ khớp một ký tự, nên chuyển sang greedy.
                if (regex.EndsWith("(.+?)", StringComparison.Ordinal))
                {
                    regex = regex[..^5] + "(.+)";
                }

                Match match;
                try
                {
                    match = Regex.Match(elementText, regex, RegexOptions.Singleline, TimeSpan.FromSeconds(1));
                }
                catch (ArgumentException exception)
                {
                    throw new Exception($"Regex không hợp lệ: {exception.Message}");
                }

                if (!match.Success)
                {
                    throw new Exception($"Regex không khớp dữ liệu element: {elementText}");
                }

                extracted = (match.Groups.Count > 1 ? match.Groups[1].Value : match.Value).Trim();
            }

            variables[saveAs] = extracted;
            variables["lastExtractedText"] = extracted;
            variables.Remove($"__fallbackValue:{saveAs}");
        }

        private static string BuildExtractionRegex(string? sampleInput, string? sampleOutput)
        {
            string input = sampleInput ?? string.Empty;
            string output = sampleOutput ?? string.Empty;
            int outputIndex = input.IndexOf(output, StringComparison.Ordinal);

            if (string.IsNullOrEmpty(output) || outputIndex < 0)
            {
                throw new Exception("Kết quả mẫu phải nằm trong dữ liệu mẫu");
            }

            string prefix = Regex.Escape(input[..outputIndex]);
            string suffix = Regex.Escape(input[(outputIndex + output.Length)..]);
            string capture = output.All(char.IsDigit)
                ? @"(\d+)"
                : string.IsNullOrEmpty(suffix)
                    ? @"(.+)"
                    : @"(.+?)";

            return prefix + capture + suffix;
        }

        private static void RunSwipeNode(
            string deviceId,
            WorkflowNodeRequest node
        )
        {
            SwipeConfig? config =
                WorkflowNodeConfigParser
                    .Parse<SwipeConfig>(node);

            if (config == null)
            {
                throw new Exception(
                    "Swipe thiếu config"
                );
            }

            AdbService.Swipe(
                deviceId,
                config.X1,
                config.Y1,
                config.X2,
                config.Y2,
                config.Duration
            );
        }

        private static void RunPressKeyNode(
            string deviceId,
            WorkflowNodeRequest node
        )
        {
            PressKeyConfig? config =
                WorkflowNodeConfigParser
                    .Parse<PressKeyConfig>(node);

            if (config == null)
            {
                throw new Exception(
                    "Press Key thiếu config"
                );
            }

            AdbService.PressKey(
                deviceId,
                config.KeyCode
            );
        }

        private static void RunCheckApkDownloadNode(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            CheckApkDownloadConfig? config = WorkflowNodeConfigParser
                .Parse<CheckApkDownloadConfigWrapper>(node)?.CheckApkDownload;
            string fileName = WorkflowVariableHelper
                .ReplaceVariables(config?.FileName, variables).Trim();

            if (string.IsNullOrWhiteSpace(fileName))
                throw new InvalidOperationException("Chưa nhập tên file APK cần kiểm tra.");

            string output = AdbService.GetNotificationDump(deviceId);
            string fileNamePattern = Regex.Escape(fileName);
            if (fileName.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                fileNamePattern = Regex.Escape(fileName.Substring(0, fileName.Length - 4))
                    + @"(?: \((?:[1-9]|10)\))?\.apk";
            }
            // Match the notification title, not a channel name or another notification's progress.
            bool found = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Any(line => Regex.IsMatch(
                    line,
                    @"^\s*android\.title=String \(" + fileNamePattern + @"\)\s*$",
                    RegexOptions.IgnoreCase
                ));

            if (!found)
                throw new InvalidOperationException($"Không thấy thông báo tải {fileName} trên thiết bị.");
        }

        private static void RunShellNode(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            ShellConfig? config =
                WorkflowNodeConfigParser
                    .Parse<ShellConfig>(node);

            string command =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        config?.Command,
                        variables
                    );

            if (string.IsNullOrWhiteSpace(command))
            {
                return;
            }

            AdbService.ShellNoReturn(
                deviceId,
                command
            );
        }

        private async Task RunChangePhoneNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Func<
                string,
                RandomDeviceRequest,
                Task<DeviceModel?>
            > randomDeviceInfoAsync,
            Func<
                string,
                DeviceModel,
                bool,
                Task
            > changeDeviceInfoAsync
        )
        {
            ChangePhoneConfig? config =
                WorkflowNodeConfigParser
                    .Parse<ChangePhoneConfigWrapper>(node)?
                    .ChangePhone;

            if (config == null)
            {
                throw new Exception(
                    "Thiếu config changePhone"
                );
            }

            if (
                (
                    config.IsFakeSim ||
                    config.IsChangeTimeZone ||
                    config.IsFakeLocation
                ) &&
                string.IsNullOrWhiteSpace(
                    config.CountryCode
                )
            )
            {
                throw new Exception(
                    "Change Phone cần chọn Country"
                );
            }

            RandomDeviceRequest randomRequest =
                BuildRandomDeviceInfoRequest(
                    config
                );

            ApplyCarrierValue(
                randomRequest,
                config
            );

            DeviceModel? randomInfo =
                await randomDeviceInfoAsync(
                    deviceId,
                    randomRequest
                );

            if (randomInfo == null)
            {
                throw new Exception(
                    "Random device info thất bại"
                );
            }

            randomInfo.DeviceId =
                deviceId;

            randomInfo.SerialNo =
                string.IsNullOrWhiteSpace(
                    randomInfo.SerialNo
                )
                    ? deviceId
                    : randomInfo.SerialNo;

            SaveDeviceConfig(
                deviceId,
                randomRequest
            );

            await changeDeviceInfoAsync(
                deviceId,
                randomInfo,
                config.ResetFactory
            );
        }

        private async Task RunConnectWifiNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            ConnectWifiConfig config = WorkflowNodeConfigParser
                .Parse<ConnectWifiConfigWrapper>(node)?
                .ConnectWifi ?? throw new Exception("Kết nối Wi-Fi thiếu config");
            string ssid = config.Ssid ?? string.Empty;
            string password = config.Password ?? string.Empty;
            if (string.IsNullOrWhiteSpace(ssid))
                throw new Exception("Kết nối Wi-Fi cần nhập SSID");
            if (string.IsNullOrWhiteSpace(password))
                throw new Exception("Kết nối Wi-Fi cần nhập mật khẩu");

            // Keep the credentials only in process and scoped to this workflow's
            // variables dictionary. They must not be exposed in workflow output.
            _wifiReconnectContexts.GetOrCreateValue(variables).Context = new(
                ssid,
                password
            );

            int rebootThreshold = Math.Clamp(
                config.RebootAfterConsecutiveFailures,
                1,
                20
            );

            try
            {
                await ConnectWifiAsync(
                    deviceId,
                    ssid,
                    password,
                    config.CheckInternetAndReboot,
                    onStatusChanged,
                    cancellationToken
                );

                if (config.CheckInternetAndReboot)
                {
                    _wifiInternetWatchdog.RecordSuccess(deviceId);
                }
            }
            catch (WifiInternetUnavailableException exception)
                when (config.CheckInternetAndReboot)
            {
                bool modemNotificationSent = false;
                WifiInternetFailureResult failure =
                    await _wifiInternetWatchdog.RecordFailureAsync(
                        deviceId,
                        rebootThreshold,
                        cancellationToken
                    );

                variables["restartWorkflowCycle"] = true;
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"Wi-Fi không kết nối được hoặc mất Internet " +
                    $"({failure.ConsecutiveFailures}/{rebootThreshold})"
                );

                if (failure.RebootRequested && failure.RebootResult != null)
                {
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        failure.RebootResult.Message
                    );

                    try
                    {
                        await _telegramNotificationService.SendModemRebootAsync(
                            deviceId,
                            node,
                            failure.RebootResult,
                            rebootThreshold,
                            cancellationToken
                        );
                        modemNotificationSent = true;
                    }
                    catch (Exception telegramCancellation) when (
                        WorkflowCancellationPolicy.ShouldPropagate(
                            telegramCancellation,
                            cancellationToken))
                    {
                        throw;
                    }
                    catch (Exception telegramException)
                    {
                        onWarning?.Invoke(
                            $"Gửi thông báo Telegram về kết quả reboot modem thất bại: " +
                            telegramException.Message
                        );
                    }
                }

                throw new WifiInternetUnavailableException(
                    $"Wi-Fi {ssid} không kết nối được hoặc không truy cập được Internet " +
                    $"({failure.ConsecutiveFailures}/{rebootThreshold})",
                    exception,
                    modemNotificationSent
                );
            }
        }

        private static async Task ConnectWifiAsync(
            string deviceId,
            string ssid,
            string password,
            bool verifyInternet,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            string wifiStatus = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                ["shell", "cmd", "wifi", "status"],
                cancellationToken: cancellationToken
            );
            if (await IsConnectedToWifiAsync(
                deviceId,
                wifiStatus,
                ssid,
                cancellationToken
            ))
            {
                if (!verifyInternet)
                {
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Thiết bị đã kết nối đúng Wi-Fi {ssid}"
                    );
                    return;
                }

                try
                {
                    await VerifyDeviceDirectInternetConnectivityAsync(
                        deviceId,
                        cancellationToken
                    );
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Thiết bị đã kết nối đúng Wi-Fi {ssid} và truy cập được Internet"
                    );
                    return;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Wi-Fi {ssid} không truy cập được Internet, đang kết nối lại"
                    );
                }
            }

            Exception? lastInternetError = null;
            const int internetCheckAttempts = 3;
            const int wifiReconnectAttempts = 3;
            string connectOutput = string.Empty;

            for (
                int reconnectAttempt = 1;
                reconnectAttempt <= wifiReconnectAttempts;
                reconnectAttempt++
            )
            {
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"Đang xoá mạng đã lưu và kết nối lại Wi-Fi {ssid} " +
                    $"lần {reconnectAttempt}/{wifiReconnectAttempts}"
                );
                await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    ["shell", "svc", "wifi", "enable"],
                    cancellationToken: cancellationToken
                );
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                await ForgetSavedWifiNetworksAsync(
                    deviceId,
                    cancellationToken
                );

                connectOutput = await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    [
                        "shell",
                        "cmd",
                        "wifi",
                        "connect-network",
                        QuoteAndroidShellArgument(ssid),
                        "wpa2",
                        QuoteAndroidShellArgument(password)
                    ],
                    cancellationToken: cancellationToken
                );

                // "Connection initiated" is only an acknowledgement from Android.
                // Give the supplicant time to associate before deleting the network
                // and starting another reconnect attempt.
                bool wifiConnected = await WaitForWifiConnectionAsync(
                    async token =>
                    {
                        wifiStatus = await AdbCommandService.ExecuteAdbAsync(
                            deviceId, ["shell", "cmd", "wifi", "status"], cancellationToken: token);
                        return await IsConnectedToWifiAsync(deviceId, wifiStatus, ssid, token);
                    },
                    Task.Delay,
                    cancellationToken
                );
                if (!wifiConnected)
                    continue;

                for (int internetAttempt = 1; internetAttempt <= internetCheckAttempts; internetAttempt++)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                    wifiStatus = await AdbCommandService.ExecuteAdbAsync(
                        deviceId,
                        ["shell", "cmd", "wifi", "status"],
                        cancellationToken: cancellationToken
                    );
                    if (await IsConnectedToWifiAsync(
                        deviceId,
                        wifiStatus,
                        ssid,
                        cancellationToken
                    ))
                    {
                        if (!verifyInternet)
                        {
                            await StatusNotifier.NotifyAsync(
                                onStatusChanged,
                                $"Đã kết nối Wi-Fi {ssid}"
                            );
                            return;
                        }

                        try
                        {
                            await VerifyDeviceDirectInternetConnectivityAsync(
                                deviceId,
                                cancellationToken
                            );
                            await StatusNotifier.NotifyAsync(
                                onStatusChanged,
                                $"Đã kết nối Wi-Fi {ssid} và truy cập được Internet"
                            );
                            return;
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            lastInternetError = ex;
                        }
                    }

                    await StatusNotifier.NotifyAsync(
                        onStatusChanged,
                        $"Wi-Fi {ssid} chưa có Internet: lượt kết nối " +
                        $"{reconnectAttempt}/{wifiReconnectAttempts}, kiểm tra " +
                        $"{internetAttempt}/{internetCheckAttempts}"
                    );
                }
            }

            if (lastInternetError != null)
            {
                throw new WifiInternetUnavailableException(
                    $"Wi-Fi {ssid} vẫn không có Internet sau 3 lượt xoá và kết nối lại",
                    lastInternetError
                );
            }

            throw new WifiInternetUnavailableException(
                $"Không thể kết nối đúng Wi-Fi {ssid}. " +
                $"Kết quả: {connectOutput.Trim()}",
                new InvalidOperationException("Android chưa xác nhận kết nối Wi-Fi sau các lần thử")
            );
        }

        internal static async Task<bool> WaitForWifiConnectionAsync(
            Func<CancellationToken, Task<bool>> isConnected,
            Func<TimeSpan, CancellationToken, Task> delay,
            CancellationToken cancellationToken)
        {
            const int maxChecks = 15;
            for (int check = 0; check < maxChecks; check++)
            {
                if (await isConnected(cancellationToken)) return true;
                if (check + 1 < maxChecks)
                    await delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
            return false;
        }

        private static async Task ForgetSavedWifiNetworksAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            string savedNetworks = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                ["shell", "cmd", "wifi", "list-networks"],
                cancellationToken: cancellationToken
            );

            MatchCollection networkIdMatches = Regex.Matches(
                savedNetworks,
                @"(?m)^\s*(\d+)\s+"
            );

            foreach (Match match in networkIdMatches)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    ["shell", "cmd", "wifi", "forget-network", match.Groups[1].Value],
                    cancellationToken: cancellationToken
                );
            }
        }

        private static async Task<string> VerifyDeviceDirectInternetConnectivityAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            // Android only removes the "no Internet" warning after the active
            // Wi-Fi network has been validated by ConnectivityService. A ping
            // alone is not sufficient because ICMP may still work while the
            // network is captive, partially routed, or otherwise unvalidated.
            bool androidValidated = false;
            try
            {
                await VerifyDeviceInternetConnectivityAsync(
                    deviceId,
                    cancellationToken
                );
                androidValidated = true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // HTTP can still prove the direct Wi-Fi path on ROMs where
                // Android's validation state is stale because of a bad proxy.
            }

            bool hasCurl = await HasDeviceCurlAsync(deviceId, cancellationToken);
            if (hasCurl)
            {
                await VerifyDeviceHttpConnectivityAsync(
                    deviceId,
                    cancellationToken
                );
            }
            else if (!androidValidated)
            {
                throw new Exception(
                    $"Thiết bị {deviceId} không có curl và Android chưa xác nhận Internet"
                );
            }

            string[] pingTargets = ["1.1.1.1", "8.8.8.8"];
            foreach (string target in pingTargets)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    string output = await AdbCommandService.ExecuteAdbAsync(
                        deviceId,
                        [
                            "shell",
                            "ping",
                            "-c",
                            "1",
                            "-W",
                            "5",
                            target
                        ],
                        cancellationToken: cancellationToken
                    );

                    if (
                        output.Contains("bytes from", StringComparison.OrdinalIgnoreCase) &&
                        !output.Contains("100% packet loss", StringComparison.OrdinalIgnoreCase)
                    )
                    {
                        return target;
                    }
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    // Thử địa chỉ Internet kế tiếp từ chính thiết bị.
                }
            }

            throw new Exception(
                $"Thiết bị {deviceId} đã kết nối Wi-Fi nhưng không truy cập được Internet"
            );
        }

        private static async Task VerifyDeviceHttpConnectivityAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            string[] endpoints =
            [
                "https://connectivitycheck.gstatic.com/generate_204",
                "https://www.google.com/generate_204"
            ];

            foreach (string endpoint in endpoints)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    string statusCode = (
                        await AdbCommandService.ExecuteAdbAsync(
                            deviceId,
                            [
                                "shell",
                                "curl",
                                "-sS",
                                "-o",
                                "/dev/null",
                                "-w",
                                "%{http_code}",
                                "--connect-timeout",
                                "5",
                                "--max-time",
                                "10",
                                "--noproxy",
                                "'*'",
                                endpoint
                            ],
                            cancellationToken: cancellationToken
                        )
                    ).Trim();

                    if (statusCode == "204")
                    {
                        return;
                    }
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    // Thử endpoint HTTP kế tiếp trực tiếp từ thiết bị.
                }
            }

            throw new Exception(
                $"Thiết bị {deviceId} không truy cập được HTTP qua Wi-Fi"
            );
        }

        private static async Task<bool> HasDeviceCurlAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            try
            {
                string curlPath = await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    ["shell", "command", "-v", "curl"],
                    cancellationToken: cancellationToken
                );
                return !string.IsNullOrWhiteSpace(curlPath);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                return false;
            }
        }

        private static async Task<bool> IsConnectedToWifiAsync(
            string deviceId,
            string status,
            string ssid,
            CancellationToken cancellationToken
        )
        {
            bool statusMatches =
                status.Contains("Supplicant state: COMPLETED", StringComparison.OrdinalIgnoreCase) &&
                (
                    status.Contains($"SSID: {ssid},", StringComparison.Ordinal) ||
                    status.Contains($"SSID: \"{ssid}\"", StringComparison.Ordinal)
                );
            if (statusMatches)
                return true;

            // Một số máy fake WifiInfo/SSID hiển thị. ConnectivityService vẫn giữ
            // SSID cấu hình thật trong active Wi-Fi NetworkAgentInfo.
            string connectivity = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                ["shell", "dumpsys", "connectivity"],
                cancellationToken: cancellationToken
            );
            int wifiNetworkIndex = connectivity.IndexOf(
                "ni{WIFI CONNECTED",
                StringComparison.OrdinalIgnoreCase
            );
            if (wifiNetworkIndex < 0)
                return false;

            int nextNetworkIndex = connectivity.IndexOf(
                "NetworkAgentInfo{",
                wifiNetworkIndex + 1,
                StringComparison.OrdinalIgnoreCase
            );
            string activeWifiNetwork = nextNetworkIndex > wifiNetworkIndex
                ? connectivity[wifiNetworkIndex..nextNetworkIndex]
                : connectivity[wifiNetworkIndex..];

            return activeWifiNetwork.Contains(
                $"SSID=\"{ssid}\"",
                StringComparison.Ordinal
            );
        }

        private static string QuoteAndroidShellArgument(string value) =>
            $"'{value.Replace("'", "'\\''", StringComparison.Ordinal)}'";

        private async Task RunAttachProxyNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            ProxyNodeConfig? proxyConfig = WorkflowNodeConfigParser.Parse<ProxyNodeConfigWrapper>(node)?.Proxy;
            string proxyInput = string.Equals(proxyConfig?.Action, "get_and_set", StringComparison.OrdinalIgnoreCase)
                ? "{{proxy}}"
                : proxyConfig?.Value?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(proxyInput))
                throw new Exception("Proxy không được để trống. Hãy nhập biến {{proxy}}, IP:port hoặc :0");

            string proxy =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        proxyInput,
                        variables
                    )
                    .Trim();

            /*
             * Bỏ trống hoặc biến chưa được resolve
             * thì tự lấy proxy từ provider.
             */
            if (
                string.IsNullOrWhiteSpace(proxy) ||
                proxy.Contains(
                    "{{",
                    StringComparison.Ordinal
                )
            )
            {
                proxy =
                    await _workflowVariableService
                        .EnsureProxyAsync(
                            deviceId,
                            variables
                        );
            }

            if (
                string.Equals(
                    proxy,
                    ":0",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                AdbService.ChangeHttpProxy(
                    ":0",
                    deviceId
                );
                await AuthenticatedProxyRelay.DetachAsync(deviceId, cancellationToken);

                string currentProxy = string.Empty;

                for (int retry = 0; retry < 5; retry++)
                {
                    await Task.Delay(200, cancellationToken);

                    currentProxy =
                        AdbService.GetSetting(
                            "http_proxy",
                            deviceId
                        )
                        .Trim();

                    if (
                        string.IsNullOrWhiteSpace(currentProxy) ||
                        string.Equals(
                            currentProxy,
                            ":0",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
                        break;
                    }
                }

                if (
                    !string.IsNullOrWhiteSpace(currentProxy) &&
                    !string.Equals(
                        currentProxy,
                        ":0",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    throw new Exception(
                        $"Xoá proxy thất bại. Current={currentProxy}"
                    );
                }

                variables["proxy"] =
                    string.Empty;

                variables["currentProxy"] =
                    string.Empty;

                variables["lastProxyOutput"] =
                    currentProxy;

                return;
            }

            bool checkDuplicate = proxyConfig?.ShouldCheckDuplicate(variables.GetValueOrDefault("runType")?.ToString()) == true;
            if (checkDuplicate && await ProxyHistoryService.Default.IsDuplicateAsync(proxy, cancellationToken))
                throw new InvalidOperationException("Host proxy đã trùng với lần lấy trước trong lịch sử proxy");

            string normalizedProxy;
            if (TryParseAuthenticatedProxy(proxy, out string proxyHost, out int proxyPort,
                out string proxyUser, out string proxyPassword))
            {
                int configuredLocalPort = string.Equals(
                    variables.GetValueOrDefault("__proxyRelaySource")?.ToString(), proxy,
                    StringComparison.Ordinal) &&
                    variables.TryGetValue("__proxyRelayPort", out object? relayPortValue) &&
                    int.TryParse(relayPortValue?.ToString(), out int parsedLocalPort)
                        ? parsedLocalPort : 0;
                normalizedProxy = await AuthenticatedProxyRelay.AttachAsync(
                    deviceId, proxyHost, proxyPort, proxyUser, proxyPassword, cancellationToken,
                    configuredLocalPort,
                    int.TryParse(variables.GetValueOrDefault("__proxyRelayBandwidthLimitMbps")?.ToString(),
                        out int bandwidthLimitMbps) ? bandwidthLimitMbps : 0,
                    variables.GetValueOrDefault("__proxyRelayBandwidthGroup")?.ToString() ?? string.Empty);
            }
            else
            {
                normalizedProxy = NormalizeProxyEndpoint(proxy);
                if (!AuthenticatedProxyRelay.IsAttachedEndpoint(deviceId, normalizedProxy))
                    await AuthenticatedProxyRelay.DetachAsync(deviceId, cancellationToken);
            }

            string currentProxyValue = AdbService.GetSetting("http_proxy", deviceId).Trim();
            if (!string.Equals(currentProxyValue, normalizedProxy, StringComparison.OrdinalIgnoreCase))
                AdbService.ChangeHttpProxy(normalizedProxy, deviceId);

            for (int retry = 0;
                retry < 5 && !string.Equals(currentProxyValue, normalizedProxy, StringComparison.OrdinalIgnoreCase);
                retry++)
            {
                await Task.Delay(200, cancellationToken);

                currentProxyValue =
                    AdbService.GetSetting(
                        "http_proxy",
                        deviceId
                    )
                    .Trim();

                if (
                    string.Equals(
                        currentProxyValue,
                        normalizedProxy,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    break;
                }
            }

            if (
                !string.Equals(
                    currentProxyValue,
                    normalizedProxy,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                throw new Exception(
                    $"Gắn proxy thất bại. " +
                    $"Expected={normalizedProxy}, " +
                    $"Current={currentProxyValue}"
                );
            }

            variables["proxy"] =
                normalizedProxy;

            variables["currentProxy"] =
                currentProxyValue;

            variables["lastProxyOutput"] =
                currentProxyValue;

            variables.Remove("proxyPublicIp");
        }

        private static void ClearProxyVariables(
            Dictionary<string, object?> variables
        )
        {
            variables.Remove("proxy");
            variables.Remove("currentProxy");
            variables.Remove("proxyPublicIp");
            variables.Remove("proxyProviderId");
            variables.Remove("proxyProviderName");
            variables.Remove("proxyProviderApiKeyId");
            variables.Remove("proxyProviderApiKeyName");
            variables.Remove("__proxyRelayPort");
            variables.Remove("__proxyRelaySource");
            variables.Remove("__proxyRelayBandwidthLimitMbps");
            variables.Remove("__proxyRelayBandwidthGroup");
        }

        private static async Task<string> VerifyProxyConnectivityAsync(
            string proxy,
            CancellationToken cancellationToken
        )
        {
            using HttpClientHandler handler = new()
            {
                Proxy = new WebProxy($"http://{proxy}"),
                UseProxy = true
            };
            using HttpClient proxyClient = new(handler)
            {
                Timeout = TimeSpan.FromSeconds(10)
            };
            proxyClient.DefaultRequestHeaders.UserAgent.ParseAdd("H2/1.0");

            foreach (string endpoint in ProxyConnectivityEndpoints)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    string output = await proxyClient.GetStringAsync(
                        endpoint,
                        cancellationToken
                    );

                    string publicIp = output.Trim();
                    if (IPAddress.TryParse(publicIp, out _))
                        return publicIp;
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    // Thử endpoint kế tiếp nếu proxy hoặc endpoint hiện tại lỗi.
                }
            }

            throw new Exception(
                $"Proxy {proxy} không có kết nối Internet"
            );
        }

        private static async Task<string> VerifyDeviceProxyConnectivityAsync(
            string deviceId,
            string proxy,
            CancellationToken cancellationToken
        )
        {
            foreach (string endpoint in ProxyConnectivityEndpoints)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    string output = await Task.Run(
                        () => AdbService.Shell(
                            deviceId,
                            $"curl -sS --connect-timeout 5 --max-time 10 " +
                            $"--proxy http://{proxy} '{endpoint}'"
                        ),
                        cancellationToken
                    );

                    string publicIp = output.Trim();
                    if (IPAddress.TryParse(publicIp, out _))
                        return publicIp;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Thử endpoint tiếp theo trực tiếp từ thiết bị.
                }
            }

            throw new Exception(
                $"Thiết bị {deviceId} không có kết nối Internet qua proxy {proxy}"
            );
        }

        private static async Task VerifyDeviceInternetConnectivityAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            string connectivity = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                ["shell", "dumpsys", "connectivity"],
                cancellationToken: cancellationToken
            );
            int wifiNetworkIndex = connectivity.IndexOf(
                "ni{WIFI CONNECTED",
                StringComparison.OrdinalIgnoreCase
            );
            if (wifiNetworkIndex < 0)
                throw new Exception($"Thiết bị {deviceId}: Wi-Fi chưa kết nối");

            int nextNetworkIndex = connectivity.IndexOf(
                "NetworkAgentInfo{",
                wifiNetworkIndex + 1,
                StringComparison.OrdinalIgnoreCase
            );
            string wifiNetwork = nextNetworkIndex > wifiNetworkIndex
                ? connectivity[wifiNetworkIndex..nextNetworkIndex]
                : connectivity[wifiNetworkIndex..];
            if (!wifiNetwork.Contains("VALIDATED", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception(
                    $"Thiết bị {deviceId} đã kết nối Wi-Fi nhưng không có Internet"
                );
            }
        }

        private static async Task EnsureDeviceWifiConnectedAsync(
            string deviceId,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();

            // `dumpsys wifi | grep 'Wi-Fi is'` is not stable across Android
            // versions. wifi_on is the authoritative persisted state and also
            // lets us distinguish Wi-Fi being off from Wi-Fi being on but idle.
            string wifiState = (
                await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    ["shell", "settings", "get", "global", "wifi_on"],
                    cancellationToken: cancellationToken
                )
            ).Trim();
            if (wifiState == "0")
                throw new Exception($"Thiết bị {deviceId}: Wi-Fi chưa bật");

            // Some ROMs do not expose wifi_on. Retain the dumpsys fallback for
            // those devices instead of treating an unknown value as disabled.
            if (wifiState != "1" && string.Equals(
                await Task.Run(() => AdbService.CheckWifiState(deviceId), cancellationToken),
                "disabled",
                StringComparison.OrdinalIgnoreCase
            ))
            {
                throw new Exception($"Thiết bị {deviceId}: Wi-Fi chưa bật");
            }

            string wifiStatus = await AdbCommandService.ExecuteAdbAsync(
                deviceId,
                ["shell", "cmd", "wifi", "status"],
                cancellationToken: cancellationToken
            );
            bool hasConnectedSupplicant = wifiStatus.Contains(
                "Supplicant state: COMPLETED",
                StringComparison.OrdinalIgnoreCase
            );
            bool hasValidSsid = wifiStatus.Contains("SSID:", StringComparison.OrdinalIgnoreCase) &&
                !wifiStatus.Contains("<unknown ssid>", StringComparison.OrdinalIgnoreCase) &&
                !wifiStatus.Contains("SSID: <none>", StringComparison.OrdinalIgnoreCase);
            bool reportsConnected = wifiStatus.Contains(
                "Wifi is connected to",
                StringComparison.OrdinalIgnoreCase
            );

            // `cmd wifi status` on several Android/LineageOS versions omits
            // Supplicant state and/or SSID. Confirm against ConnectivityService
            // before declaring a manually connected device disconnected.
            bool isConnected = reportsConnected || (hasConnectedSupplicant && hasValidSsid);
            if (!isConnected)
            {
                string connectivity = await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    ["shell", "dumpsys", "connectivity"],
                    cancellationToken: cancellationToken
                );
                isConnected = connectivity.Contains(
                    "ni{WIFI CONNECTED",
                    StringComparison.OrdinalIgnoreCase
                ) || Regex.IsMatch(
                    connectivity,
                    @"NetworkAgentInfo\{[^\r\n]*(?:WIFI[^\r\n]*CONNECTED|CONNECTED[^\r\n]*WIFI)",
                    RegexOptions.IgnoreCase
                );
            }

            if (!isConnected)
            {
                throw new WifiNotConnectedException(
                    $"Thiết bị {deviceId}: Wi-Fi đang bật nhưng chưa kết nối mạng nào"
                );
            }
        }

        private sealed record WifiReconnectContext(
            string Ssid,
            string Password
        );

        private sealed class WifiReconnectContextHolder
        {
            public WifiReconnectContext? Context { get; set; }
        }

        private sealed class WifiNotConnectedException : Exception
        {
            public WifiNotConnectedException(string message)
                : base(message)
            {
            }
        }

        private static async Task RunApiRequestNodeAsync(
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            CancellationToken cancellationToken
        )
        {
            ApiRequestConfig? config =
                WorkflowNodeConfigParser
                    .Parse<ApiRequestConfigWrapper>(node)?
                    .Api;

            if (config == null)
            {
                throw new Exception(
                    "Call API thiếu config"
                );
            }

            string method =
                string.IsNullOrWhiteSpace(
                    config.Method
                )
                    ? "GET"
                    : config.Method
                        .Trim()
                        .ToUpperInvariant();

            string url =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        config.Url,
                        variables
                    );

            if (string.IsNullOrWhiteSpace(url))
            {
                throw new Exception(
                    "Call API thiếu url"
                );
            }

            using HttpRequestMessage request =
                new(
                    new HttpMethod(method),
                    url
                );

            foreach (
                ApiRequestHeader header
                in config.Headers
            )
            {
                string key =
                    header.Key?.Trim()
                    ?? string.Empty;

                string value =
                    WorkflowVariableHelper
                        .ReplaceVariables(
                            header.Value,
                            variables
                        );

                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                request.Headers.TryAddWithoutValidation(
                    key,
                    value
                );
            }

            if (
                method == "POST" ||
                method == "PUT" ||
                method == "PATCH" ||
                method == "DELETE"
            )
            {
                string body =
                    WorkflowVariableHelper
                        .ReplaceVariables(
                            config.Body,
                            variables
                        );

                if (!string.IsNullOrWhiteSpace(body))
                {
                    request.Content =
                        new StringContent(
                            body,
                            Encoding.UTF8,
                            "application/json"
                        );
                }
            }

            using HttpResponseMessage response =
                await HttpClient.SendAsync(request, cancellationToken);

            string responseText =
                await response.Content
                    .ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"Call API thất bại: " +
                    $"{(int)response.StatusCode} - " +
                    responseText
                );
            }

            string saveAs =
                config.SaveAs?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(saveAs))
            {
                return;
            }

            variables[saveAs] =
                WorkflowJsonHelper.ExtractValue(
                    responseText,
                    config.ResponsePath
                );
        }

        private static void RunSetVariableNode(
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            SetVariableConfig? config =
                WorkflowNodeConfigParser
                    .Parse<SetVariableConfigWrapper>(node)?
                    .Variable;

            if (config == null)
            {
                throw new Exception(
                    "Set Variable thiếu config"
                );
            }

            string variableName =
                config.VariableName?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(variableName))
            {
                throw new Exception(
                    "Set Variable thiếu variableName"
                );
            }

            string value =
                WorkflowVariableHelper
                    .ReplaceVariables(
                        config.Value,
                        variables
                    );

            variables[variableName] =
                value;
        }

        private static void RunRandomTextNode(
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables
        )
        {
            RandomTextConfig config =
                WorkflowNodeConfigParser
                    .Parse<RandomTextConfigWrapper>(node)?
                    .RandomText
                ?? new RandomTextConfig();

            string variableName =
                string.IsNullOrWhiteSpace(
                    config.VariableName
                )
                    ? "password"
                    : config.VariableName.Trim();

            string value =
                RandomService.GeneratePasswordText(
                    mode:
                        config.Mode
                        ?? "randomAll",

                    minYear:
                        config.MinYear,

                    maxYear:
                        config.MaxYear,

                    numberLength:
                        config.NumberLength
                );

            variables[variableName] =
                value;
        }

        private async Task RunCaptchaNodeAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Dictionary<string, object?> variables,
            Action<string>? onWarning,
            Func<string, string?, Task>? onStatusChanged,
            CancellationToken cancellationToken
        )
        {
            CaptchaConfig config =
                WorkflowNodeConfigParser
                    .Parse<CaptchaConfigWrapper>(node)?
                    .Captcha
                ?? new CaptchaConfig();

            string variableName =
                string.IsNullOrWhiteSpace(config.VariableName)
                    ? "captchaText"
                    : config.VariableName.Trim();

            int timeLimitSeconds =
                config.TimeLimitSeconds > 0
                    ? config.TimeLimitSeconds
                    : 10;

            string audioPath = await ScrcpyService.RecordDeviceAudioAsync(
                deviceId,
                timeLimitSeconds,
                config.PlayAudioOnComputer,
                cancellationToken
            );
            variables[$"{variableName}AudioPath"] = audioPath;

            using WhisperTranscriptionService transcriptionService = new();
            using CancellationTokenSource solveTimeoutSource =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            double transcriptionTimeoutSeconds = Math.Clamp(timeLimitSeconds * 3.0, 30, 300);
            solveTimeoutSource.CancelAfter(TimeSpan.FromSeconds(transcriptionTimeoutSeconds));

            try
            {
                variables[variableName] =
                    await transcriptionService.TranscribeEnglishAsync(
                        audioPath,
                        solveTimeoutSource.Token
                    );
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                variables[variableName] = string.Empty;
                string warning =
                    $"Giải CAPTCHA quá {transcriptionTimeoutSeconds:0} giây - đã bỏ qua";
                onWarning?.Invoke(
                    $"{warning}: deviceId={deviceId}, nodeId={node.Id}"
                );
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    $"{node.ActionText.Trim()} - {warning}"
                );
            }

            string captchaText = variables[variableName]?.ToString()?.Trim() ?? string.Empty;
            await StatusNotifier.NotifyAsync(
                onStatusChanged,
                string.IsNullOrWhiteSpace(captchaText)
                    ? "CAPTCHA âm thanh - không nhận được văn bản"
                    : $"CAPTCHA âm thanh - văn bản nhận được: {captchaText}"
            );

            NodeBaseConfig? nodeConfig = WorkflowNodeConfigParser.Parse<NodeBaseConfig>(node);
            if ((nodeConfig?.RestartCycleOnError == true ||
                 nodeConfig?.StopAllLoopsOnError == true ||
                 config.FailOnEmpty) &&
                string.IsNullOrWhiteSpace(variables[variableName]?.ToString()))
                throw new InvalidOperationException("CAPTCHA âm thanh không có văn bản");

        }

        private static RandomDeviceRequest
            BuildRandomDeviceInfoRequest(
                ChangePhoneConfig config
            )
        {
            return new RandomDeviceRequest
            {
                Brand = string.Empty,
                Model = string.Empty,
                Release = string.Empty,

                CountryCode = config.CountryCode,
                CountryName = config.CountryName,
                CarrierName = config.CarrierName,
                CarrierMnc = config.CarrierMnc,
                FixedSimCode = config.FixedSimCode,

                IsAutoRandom = config.IsAutoRandom,
                SetMediaVolumeAfterChange = config.SetMediaVolumeAfterChange,
                IsFakeSim = config.IsFakeSim,

                SelectPassSafetyNetDevice =
                    config.SelectPassSafetyNetDevice,

                IsFakeDeviceMacAddress =
                    config.IsFakeDeviceMacAddress,

                IsFakeWifiMacAddress =
                    config.IsFakeWifiMacAddress,

                IsRemoveGGAccountOnChanger =
                    config.IsRemoveGGAccountOnChanger,

                IsNotWipeGGAccountOnChanger =
                    config.IsNotWipeGGAccountOnChanger,

                IsUnInstallOnChanger =
                    config.IsUnInstallOnChanger,

                IsRandomCarrier =
                    config.IsRandomCarrier,

                IsChangeTimeZone =
                    config.IsChangeTimeZone,

                IsFakeLocation =
                    config.IsFakeLocation,

                IsUseManualWifiName =
                    config.IsUseManualWifiName,

                WifiName =
                    config.WifiName
            };
        }

        private static void ApplyCarrierValue(
            RandomDeviceRequest randomRequest,
            ChangePhoneConfig config
        )
        {
            if (
                string.IsNullOrWhiteSpace(
                    config.CarrierValue
                ) ||
                !config.CarrierValue.Contains('|')
            )
            {
                return;
            }

            string[] parts =
                config.CarrierValue.Split('|');

            if (parts.Length < 2)
            {
                return;
            }

            if (
                string.IsNullOrWhiteSpace(
                    randomRequest.CarrierName
                )
            )
            {
                randomRequest.CarrierName =
                    parts[0];
            }

            if (
                string.IsNullOrWhiteSpace(
                    randomRequest.CarrierMnc
                )
            )
            {
                randomRequest.CarrierMnc =
                    parts[1];
            }
        }

        private void SaveDeviceConfig(
            string deviceId,
            RandomDeviceRequest randomRequest
        )
        {
            DeviceConfigModel deviceConfig =
                _deviceConfigService
                    .LoadConfigForDevice(deviceId);

            deviceConfig.Serial =
                deviceId;

            deviceConfig.IsFakeSim =
                randomRequest.IsFakeSim;

            deviceConfig.SelectPassSafetyNetDevice =
                randomRequest.SelectPassSafetyNetDevice;

            deviceConfig.IsFakeDeviceMacAddress =
                randomRequest.IsFakeDeviceMacAddress;

            deviceConfig.IsFakeWifiMacAddress =
                randomRequest.IsFakeWifiMacAddress;

            deviceConfig.IsRemoveGGAccountOnChanger =
                randomRequest.IsRemoveGGAccountOnChanger;

            deviceConfig.IsNotWipeGGAccountOnChanger =
                randomRequest.IsNotWipeGGAccountOnChanger;

            deviceConfig.IsUnInstallOnChanger =
                randomRequest.IsUnInstallOnChanger;

            deviceConfig.CountryCode =
                randomRequest.CountryCode
                ?? string.Empty;

            deviceConfig.CarrierName =
                randomRequest.CarrierName
                ?? string.Empty;

            deviceConfig.FixedSimCode =
                randomRequest.FixedSimCode
                ?? string.Empty;

            deviceConfig.IsChangeTimeZone =
                randomRequest.IsChangeTimeZone;

            deviceConfig.IsFakeLocation =
                randomRequest.IsFakeLocation;

            deviceConfig.SetMediaVolumeAfterChange =
                randomRequest.SetMediaVolumeAfterChange;

            deviceConfig.IsRandomCarrier =
                randomRequest.IsRandomCarrier;

            deviceConfig.IsUseManualWifiName =
                randomRequest.IsUseManualWifiName;

            deviceConfig.WifiName =
                randomRequest.WifiName
                ?? string.Empty;

            _deviceConfigService
                .SaveConfigForDevice(deviceConfig);
        }

        internal static string NormalizeProxyEndpoint(
            string proxy
        )
        {
            string raw = proxy.Trim();

            if (string.IsNullOrWhiteSpace(raw))
            {
                throw new Exception(
                    "Proxy không được để trống"
                );
            }

            string uriValue =
                raw.Contains("://")
                    ? raw
                    : $"http://{raw}";

            int portSeparator = raw.LastIndexOf(':');
            bool hasExplicitPort = portSeparator > 0 &&
                int.TryParse(raw[(portSeparator + 1)..], out int explicitPort) &&
                explicitPort is > 0 and <= 65535;
            if (
                !hasExplicitPort ||
                !Uri.TryCreate(
                    uriValue,
                    UriKind.Absolute,
                    out Uri? uri
                ) ||
                string.IsNullOrWhiteSpace(uri.Host) ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                uri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment) ||
                uri.Port <= 0 ||
                uri.Port > 65535
            )
            {
                throw new Exception(
                    "Proxy không đúng định dạng host:port"
                );
            }

            return $"{uri.Host}:{uri.Port}";
        }

        internal static bool TryParseAuthenticatedProxy(string value, out string host, out int port,
            out string user, out string password)
        {
            host = user = password = string.Empty;
            port = 0;
            string raw = value.Trim();
            if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttp || string.IsNullOrEmpty(uri.UserInfo) ||
                    uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0)
                    return false;
                var credentials = uri.UserInfo.Split(':', 2);
                if (credentials.Length != 2 || credentials.Any(string.IsNullOrEmpty)) return false;
                host = uri.Host;
                port = uri.Port;
                user = Uri.UnescapeDataString(credentials[0]);
                password = Uri.UnescapeDataString(credentials[1]);
                return port is > 0 and <= 65535;
            }

            var parts = raw.Split(':', 4);
            if (parts.Length != 4 || string.IsNullOrWhiteSpace(parts[0]) ||
                !int.TryParse(parts[1], out port) || port is < 1 or > 65535 ||
                string.IsNullOrWhiteSpace(parts[2]) || string.IsNullOrEmpty(parts[3])) return false;
            host = parts[0];
            user = parts[2];
            password = parts[3];
            return true;
        }
    }

    internal sealed class WifiInternetUnavailableException : Exception
    {
        public WifiInternetUnavailableException(
            string message,
            Exception innerException,
            bool modemNotificationSent = false
        ) : base(message, innerException)
        {
            ModemNotificationSent = modemNotificationSent;
        }

        public bool ModemNotificationSent { get; }
    }
}
