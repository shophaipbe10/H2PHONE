namespace H2.Server.Android.Services.Workflow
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
