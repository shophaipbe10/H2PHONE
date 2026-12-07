namespace H2.Server.Android.Services.Network
{
    public enum ModemRebootStatus
    {
        Success,
        AuthenticationFailed,
        ModemUnavailable,
        Unknown,
        AlreadyRebooting,
        CooldownActive,
        Disabled
    }

    public sealed record ModemRebootResult(
        ModemRebootStatus Status,
        string Message
    )
    {
        public bool Success => Status == ModemRebootStatus.Success;
    }
}
