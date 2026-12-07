using System.Net.Http.Json;
using H2.Server.Android.Requests.Workflow;
using H2.Server.Android.Services.Network;
using H2.Server.Android.Services.Workflow;

namespace H2.Server.Android.Services.Notifications
{
    public sealed class TelegramNotificationService
    {
        private const string BotToken = "7997653909:AAEwla3aKPb-511u_-KDr4W6dMdqlaOclHI";
        private const string SystemChatId = "-1004426529945";
        private const string QuotaStatisticsChatId = "-1004470933742";
        private const string ApkChatId = "-1004414452762";

        private readonly HttpClient _httpClient;

        public TelegramNotificationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(BotToken) &&
            !string.IsNullOrWhiteSpace(SystemChatId) &&
            !string.IsNullOrWhiteSpace(QuotaStatisticsChatId);

        public async Task SendProviderSwitchAsync(
            string deviceId, string providerType, string api, string providerName,
            int failedCalls, Exception error, IReadOnlyDictionary<string, object?> variables,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured) return;
            string? workflowName = GetVariableText(variables, "workflowName");
            string? rootWorkflowName = GetVariableText(variables, "rootWorkflowName");
            List<string> messageLines =
            [
                "🔄 H2 PHONE - Đổi Provider sau khi API lỗi",
                $"Device: {deviceId}"
            ];
            if (!string.IsNullOrWhiteSpace(rootWorkflowName) &&
                !string.Equals(rootWorkflowName, workflowName, StringComparison.OrdinalIgnoreCase))
                messageLines.Add($"Flow ngoài cùng: {rootWorkflowName}");
            messageLines.AddRange(
            [
                $"Flow đang chạy: {workflowName ?? "--"}",
                $"Loại: {providerType}",
                $"Provider lỗi: {providerName}",
                $"API: {api}",
                $"Số lần lỗi liên tiếp: {failedCalls}",
                $"Lỗi cuối: {error.Message}",
                $"Thời gian: {FormatTelegramTime()}"
            ]);
            string message = string.Join(Environment.NewLine, messageLines);
            string endpoint = $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint, new { chat_id = SystemChatId.Trim(), text = message }, cancellationToken);
            response.EnsureSuccessStatusCode();
        }

        public async Task SendNodeErrorAsync(
            string deviceId,
            WorkflowNodeRequest node,
            Exception exception,
            IReadOnlyDictionary<string, object?>? variables = null,
            CancellationToken cancellationToken = default
        )
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(
                    "Telegram chưa được cấu hình BotToken và ChatId"
                );
            }

            string actionText = string.IsNullOrWhiteSpace(node.ActionText)
                ? "(không có nội dung)"
                : node.ActionText.Trim();
            bool isApkDownloadNode = string.Equals(
                node.Type, "check_apk_download", StringComparison.OrdinalIgnoreCase
            );
            if (isApkDownloadNode)
                actionText = "Kiểm tra tải APK";
            string errorText = isApkDownloadNode &&
                exception.Message.StartsWith("Không thấy thông báo tải ", StringComparison.Ordinal)
                ? "Không thấy thông báo tải APP"
                : exception.Message;
            string[] providerErrors = errorText.Split(" | ", StringSplitOptions.RemoveEmptyEntries);
            List<string> messageLines =
            [
                "🚨 H2 PHONE - Node chạy lỗi",
                $"Device: {deviceId}",
                $"Node: {actionText}",
                $"Loại: {node.Type}",
                $"Node ID: {node.Id}"
            ];
            string? workflowName = GetVariableText(variables, "workflowName");
            string? rootWorkflowName = GetVariableText(variables, "rootWorkflowName");
            if (!string.IsNullOrWhiteSpace(workflowName))
                messageLines.Insert(2, $"Flow đang chạy: {workflowName}");
            if (!string.IsNullOrWhiteSpace(rootWorkflowName) &&
                !string.Equals(rootWorkflowName, workflowName, StringComparison.OrdinalIgnoreCase))
                messageLines.Insert(2, $"Flow ngoài cùng: {rootWorkflowName}");
            if (providerErrors.Length > 1)
            {
                messageLines.Add("Lỗi:");
                messageLines.AddRange(providerErrors.Select(error => $"• {error.Trim()}"));
            }
            else messageLines.Add($"Lỗi: {errorText}");

            string? code = GetVariableText(variables, "code");
            if (!string.IsNullOrWhiteSpace(code))
            {
                messageLines.Add($"Link đang chạy: {code}");
            }

            messageLines.Add($"Thời gian: {FormatTelegramTime()}");
            string message = string.Join(Environment.NewLine, messageLines);

            string endpoint =
                $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new
                {
                    chat_id = isApkDownloadNode
                        ? ApkChatId.Trim()
                        : SystemChatId.Trim(),
                    text = message
                },
                cancellationToken
            );
            response.EnsureSuccessStatusCode();
        }

        public async Task SendCycleProgressAsync(
            string deviceId,
            WorkflowNodeRequest node,
            string activeLink,
            IReadOnlyCollection<LinkQuotaService.ProgressSnapshot> linkProgress,
            int completedCycleCount,
            IReadOnlyCollection<string> providerNames,
            string runType,
            CancellationToken cancellationToken = default
        )
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(
                    "Telegram chưa được cấu hình BotToken và ChatId"
                );
            }

            List<string> messageLines =
            [
                $"{(string.Equals(runType, "no_reg", StringComparison.OrdinalIgnoreCase) ? "🟠" : "🟢")} H2 PHONE - Hoàn thành {completedCycleCount} lượt vòng lặp {(string.Equals(runType, "no_reg", StringComparison.OrdinalIgnoreCase) ? "NO REG" : "REG")}",
                $"Device: {deviceId}",
                $"Node: {node.ActionText.Trim()}",
                $"Link vừa chạy: {activeLink}",
                $"Provider: {(providerNames.Count == 0 ? "--" : string.Join(", ", providerNames))}",
                "Thống kê toàn bộ link:"
            ];
            messageLines.AddRange(
            [
                .. linkProgress.Select(item => string.Equals(runType, "no_reg", StringComparison.OrdinalIgnoreCase)
                    ? $"• {item.Url}: {item.Current} / {item.Target}"
                    : $"• {item.Url}: {item.Current} / {item.Target} ({item.ActivityCount})"),
                $"Tổng tất cả link: {linkProgress.Sum(item => item.Current)} / {linkProgress.Sum(item => item.Target)} quota",
                $"Thời gian: {FormatTelegramTime()}"
            ]);

            string endpoint =
                $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new
                {
                    chat_id = QuotaStatisticsChatId.Trim(),
                    text = string.Join(Environment.NewLine, messageLines)
                },
                cancellationToken
            );
            response.EnsureSuccessStatusCode();
        }

        public Task SendLoginProgressAsync(
            string deviceId,
            WorkflowNodeRequest node,
            string linkCode,
            IReadOnlyCollection<string> providerNames,
            string sourceDate,
            IReadOnlyCollection<(string Code, int Processed, int Total, int Selected, int SourceTotal)> linkProgress,
            CancellationToken cancellationToken = default
        )
        {
            string date = DateOnly.ParseExact(sourceDate, "yyyy-MM-dd").ToString("dd/MM/yyyy");
            int totalProcessed = linkProgress.Sum(item => item.Processed);
            int totalSelected = linkProgress.Sum(item => item.Total);
            List<string> lines =
            [
                "📊 H2 PHONE - Tiến độ AUTO LOGIN",
                $"Device: {deviceId}",
                $"Node: {node.ActionText.Trim()}",
                $"Link vừa chạy: {linkCode}",
                $"Provider: {(providerNames.Count == 0 ? "--" : string.Join(", ", providerNames))}",
                $"Ngày tài khoản: {date}",
                "Thống kê toàn bộ link:"
            ];
            lines.AddRange(linkProgress.Select(item =>
                $"• {item.Code}: {item.Processed} / {item.Total} " +
                $"({(item.SourceTotal == 0 ? 0 : item.Selected * 100.0 / item.SourceTotal):0.#}%)"));
            lines.AddRange(
            [
                $"Tổng tất cả link: {totalProcessed} / {totalSelected}",
                $"Thời gian: {FormatTelegramTime()}"
            ]);
            string message = string.Join(Environment.NewLine, lines);
            return SendMessageAsync(message, QuotaStatisticsChatId, cancellationToken);
        }

        public Task SendDeviceConnectionChangedAsync(
            string deviceId,
            WorkflowNodeRequest node,
            bool online,
            CancellationToken cancellationToken = default
        )
        {
            string actionText = string.IsNullOrWhiteSpace(node.ActionText)
                ? node.Type
                : node.ActionText.Trim();
            string message = string.Join(Environment.NewLine,
            [
                online ? "✅ H2 PHONE - Thiết bị đã kết nối lại" : "🚨 H2 PHONE - Thiết bị mất kết nối",
                $"Device: {deviceId}",
                $"Node đang chờ: {actionText}",
                $"Node ID: {node.Id}",
                $"Thời gian: {FormatTelegramTime()}"
            ]);

            return SendMessageAsync(
                message,
                SystemChatId,
                cancellationToken
            );
        }

        public Task SendAdbConnectionChangedAsync(
            string deviceId,
            WorkflowNodeRequest node,
            bool connected,
            CancellationToken cancellationToken = default
        )
        {
            string actionText = string.IsNullOrWhiteSpace(node.ActionText)
                ? node.Type
                : node.ActionText.Trim();
            string message = string.Join(Environment.NewLine,
            [
                connected
                    ? "✅ H2 PHONE - ADB đã hoạt động lại"
                    : "⚠️ H2 PHONE - ADB đang được reset hoặc mất kết nối tạm thời",
                $"Device: {deviceId}",
                $"Node đang chờ: {actionText}",
                $"Node ID: {node.Id}",
                connected
                    ? "Workflow tiếp tục chạy lại node đang dở."
                    : "Workflow đang giữ nguyên node và chờ ADB kết nối lại.",
                $"Thời gian: {FormatTelegramTime()}"
            ]);

            return SendMessageAsync(message, SystemChatId, cancellationToken);
        }

        public Task SendModemRebootAsync(
            string deviceId,
            WorkflowNodeRequest node,
            ModemRebootResult result,
            int consecutiveFailureThreshold,
            CancellationToken cancellationToken = default
        )
        {
            string actionText = string.IsNullOrWhiteSpace(node.ActionText)
                ? node.Type
                : node.ActionText.Trim();
            string title = result.Status switch
            {
                ModemRebootStatus.CooldownActive =>
                    "⏳ H2 PHONE - Modem đã reboot gần đây",
                ModemRebootStatus.AlreadyRebooting =>
                    "⏳ H2 PHONE - Modem đang được reboot",
                ModemRebootStatus.Disabled =>
                    "⛔ H2 PHONE - Tự reboot modem đang tắt",
                ModemRebootStatus.AuthenticationFailed or
                ModemRebootStatus.ModemUnavailable =>
                    "⚠️ H2 PHONE - Reboot modem thất bại",
                _ => "🔄 H2 PHONE - Reboot modem"
            };
            string message = string.Join(Environment.NewLine,
            [
                title,
                $"Device: {deviceId}",
                $"Node: {actionText}",
                $"Node ID: {node.Id}",
                $"Lý do: Mất Internet Wi-Fi {consecutiveFailureThreshold} lượt liên tiếp",
                $"Kết quả: {result.Message}",
                $"Thời gian: {FormatTelegramTime()}"
            ]);

            return SendMessageAsync(message, SystemChatId, cancellationToken);
        }

        public async Task SendAllQuotasCompletedAsync(
            string deviceId,
            WorkflowNodeRequest node,
            IReadOnlyCollection<LinkQuotaService.CompletionProgressSnapshot> quotaProgress,
            string? waitingWorkflowName = null,
            CancellationToken cancellationToken = default
        )
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(
                    "Telegram chưa được cấu hình BotToken và ChatId"
                );
            }

            List<string> messageLines =
            [
                "✅ H2 PHONE - Đã hoàn thành toàn bộ quota",
                $"Device hoàn tất cuối: {deviceId}",
                $"Node: {node.ActionText.Trim()}",
                "Thống kê cuối cùng:"
            ];
            messageLines.AddRange(
            [
                .. quotaProgress.Select(item => $"• {(item.RunType == "no_reg" ? "NO REG" : "REG")} - {item.Url}: {item.Current} / {item.Target}"),
                $"Tổng tất cả link: {quotaProgress.Sum(item => item.Current)} / {quotaProgress.Sum(item => item.Target)} quota",
                $"Thời gian: {FormatTelegramTime()}"
            ]);
            if (!string.IsNullOrWhiteSpace(waitingWorkflowName))
            {
                messageLines.Insert(3, $"Workflow chạy trong lúc chờ: {waitingWorkflowName.Trim()}");
                messageLines.Insert(4, "Trạng thái: Bắt đầu chạy trong lúc chờ ngày mới");
            }

            string endpoint =
                $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new
                {
                    chat_id = QuotaStatisticsChatId.Trim(),
                    text = string.Join(Environment.NewLine, messageLines)
                },
                cancellationToken
            );
            response.EnsureSuccessStatusCode();
        }

        private static string? GetVariableText(
            IReadOnlyDictionary<string, object?>? variables,
            string key
        )
        {
            return variables != null && variables.TryGetValue(key, out object? value)
                ? value?.ToString()
                : null;
        }

        private static string FormatTelegramTime() =>
            DateTimeOffset.Now.ToString("dd/MM/yyyy HH:mm");

        private async Task SendMessageAsync(
            string message,
            string chatId,
            CancellationToken cancellationToken
        )
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Telegram chưa được cấu hình BotToken và ChatId");

            string endpoint = $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new { chat_id = chatId.Trim(), text = message },
                cancellationToken
            );
            response.EnsureSuccessStatusCode();
        }
    }
}
