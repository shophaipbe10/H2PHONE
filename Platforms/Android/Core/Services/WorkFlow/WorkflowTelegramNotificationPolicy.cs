namespace H2.Android.Core.Services.WorkFlow
{
    internal static class WorkflowTelegramNotificationPolicy
    {
        public static bool ShouldSendNodeError(
            bool notifyTelegramOnError,
            Exception exception
        ) => notifyTelegramOnError &&
            exception is not WifiInternetUnavailableException
            {
                ModemNotificationSent: true
            };
    }
}
