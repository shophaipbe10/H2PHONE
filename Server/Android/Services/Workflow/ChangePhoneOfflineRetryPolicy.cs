namespace H2.Server.Android.Services.Workflow;

internal sealed record ChangePhoneOfflineRetryDecision(
    bool Applies,
    bool ShouldRetry,
    bool ShouldStop,
    string Message
);

internal static class ChangePhoneOfflineRetryPolicy
{
    internal const int MaximumAttempts = 3;

    internal static ChangePhoneOfflineRetryDecision Evaluate(
        string nodeType,
        bool retryUntilSuccess,
        bool adbOffline,
        int attempt
    )
    {
        if (!string.Equals(nodeType, "change_phone", StringComparison.OrdinalIgnoreCase) ||
            !retryUntilSuccess ||
            !adbOffline)
        {
            return new(false, false, false, string.Empty);
        }

        int normalizedAttempt = Math.Clamp(attempt, 1, MaximumAttempts);
        bool shouldStop = normalizedAttempt >= MaximumAttempts;
        string message = shouldStop
            ? $"ADB offline ({normalizedAttempt}/{MaximumAttempts}). Vui lòng tháo điện thoại ra kiểm tra và cắm lại main box."
            : $"ADB offline ({normalizedAttempt}/{MaximumAttempts}). Hệ thống sẽ thử lại sau 10 giây.";

        return new(true, !shouldStop, shouldStop, message);
    }
}
