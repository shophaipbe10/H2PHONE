using System.Net.Http.Json;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.WorkFlow;

namespace H2PHONE.Core.Services.Notifications
{
    public sealed class TelegramNotificationService
    {
        private const string BotToken = "7997653909:AAEwla3aKPb-511u_-KDr4W6dMdqlaOclHI";
        private const string ChatId = "6370709278";

        private readonly HttpClient _httpClient;

        public TelegramNotificationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(BotToken) &&
            !string.IsNullOrWhiteSpace(ChatId);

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
            List<string> messageLines = new()
            {
                "🚨 H2 PHONE - Node chạy lỗi",
                $"Device: {deviceId}",
                $"Node: {actionText}",
                $"Loại: {node.Type}",
                $"Node ID: {node.Id}",
                $"Lỗi: {exception.Message}"
            };

            string? linkCode = GetVariableText(variables, "linkCode");
            if (!string.IsNullOrWhiteSpace(linkCode))
            {
                messageLines.Add($"Link đang chạy: {linkCode}");
            }

            messageLines.Add($"Thời gian: {FormatTelegramTime()}");
            string message = string.Join(Environment.NewLine, messageLines);

            string endpoint =
                $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new { chat_id = ChatId.Trim(), text = message },
                cancellationToken
            );
            response.EnsureSuccessStatusCode();
        }

        public async Task SendCycleProgressAsync(
            string deviceId,
            WorkflowNodeRequest node,
            string activeLink,
            IReadOnlyCollection<LinkQuotaService.ProgressSnapshot> linkProgress,
            CancellationToken cancellationToken = default
        )
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(
                    "Telegram chưa được cấu hình BotToken và ChatId"
                );
            }

            List<string> messageLines = new()
            {
                "✅ H2 PHONE - Hoàn thành một lượt vòng lặp",
                $"Device: {deviceId}",
                $"Node: {node.ActionText.Trim()}",
                $"Link vừa chạy: {activeLink}",
                "Thống kê toàn bộ link:"
            };
            messageLines.AddRange(linkProgress.Select(item =>
                $"• {item.Url}: {item.Current} / {item.Target}"
            ));
            messageLines.Add($"Thời gian: {FormatTelegramTime()}");

            string endpoint =
                $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new
                {
                    chat_id = ChatId.Trim(),
                    text = string.Join(Environment.NewLine, messageLines)
                },
                cancellationToken
            );
            response.EnsureSuccessStatusCode();
        }

        public async Task SendProviderErrorAsync(
            string deviceId,
            WorkflowNodeRequest node,
            string providerName,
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

            List<string> messageLines = new()
            {
                "🚨 H2 PHONE - Provider đã hết retry",
                $"Device: {deviceId}",
                $"Provider: {providerName}",
                $"Node: {node.ActionText?.Trim()}",
                $"Lỗi: {exception.Message}"
            };

            string? linkCode = GetVariableText(variables, "linkCode");
            if (!string.IsNullOrWhiteSpace(linkCode))
            {
                messageLines.Add($"Link đang chạy: {linkCode}");
            }

            messageLines.Add($"Thời gian: {FormatTelegramTime()}");

            string endpoint =
                $"https://api.telegram.org/bot{BotToken.Trim()}/sendMessage";
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                endpoint,
                new
                {
                    chat_id = ChatId.Trim(),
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
    }
}
