namespace H2PHONE.Core.Services.WorkFlow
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
