namespace H2.Server.Android.Services.Adb;

public sealed class UnauthorizedAdbRecoveryPolicy
{
    private readonly object _sync = new();
    private bool _wasUnauthorized;

    public bool Observe(bool hasUnauthorized)
    {
        lock (_sync)
        {
            bool shouldRequest = hasUnauthorized && !_wasUnauthorized;
            _wasUnauthorized = hasUnauthorized;
            return shouldRequest;
        }
    }
}

