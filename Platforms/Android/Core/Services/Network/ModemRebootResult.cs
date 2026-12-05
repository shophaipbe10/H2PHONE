namespace H2.Android.Core.Services.Network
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
