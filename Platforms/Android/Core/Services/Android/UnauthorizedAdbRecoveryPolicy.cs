namespace H2.Android.Core.Services.Android;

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

