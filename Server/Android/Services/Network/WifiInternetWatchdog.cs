using System.Collections.Concurrent;

namespace H2.Server.Android.Services.Network
{
    public sealed record WifiInternetFailureResult(
        int ConsecutiveFailures,
        bool RebootRequested,
        ModemRebootResult? RebootResult
    );

    public sealed class WifiInternetWatchdog
    {
        private readonly IModemRebootService _modemRebootService;
        private readonly IModemAutoRebootSettings _autoRebootSettings;
        private readonly ConcurrentDictionary<string, int> _failureCounts =
            new(StringComparer.OrdinalIgnoreCase);

        public WifiInternetWatchdog(
            IModemRebootService modemRebootService,
            IModemAutoRebootSettings autoRebootSettings
        )
        {
            _modemRebootService = modemRebootService;
            _autoRebootSettings = autoRebootSettings;
        }

        public async Task<WifiInternetFailureResult> RecordFailureAsync(
            string deviceId,
            int configuredThreshold,
            CancellationToken cancellationToken = default
        )
        {
            int threshold = Math.Clamp(configuredThreshold, 1, 20);
            int count = _failureCounts.AddOrUpdate(
                deviceId,
                1,
                (_, current) => Math.Min(current + 1, threshold)
            );

            if (count < threshold)
            {
                return new WifiInternetFailureResult(count, false, null);
            }

            ModemRebootResult rebootResult = _autoRebootSettings.IsEnabled
                ? await _modemRebootService.RebootAsync(cancellationToken)
                : new ModemRebootResult(
                    ModemRebootStatus.Disabled,
                    "Tự reboot modem đang tắt"
                );

            if (rebootResult.Status is
                ModemRebootStatus.Success or
                ModemRebootStatus.Unknown or
                ModemRebootStatus.AlreadyRebooting or
                ModemRebootStatus.CooldownActive or
                ModemRebootStatus.Disabled)
            {
                RecordSuccess(deviceId);
            }

            return new WifiInternetFailureResult(count, true, rebootResult);
        }

        public void RecordSuccess(string deviceId)
        {
            _failureCounts.TryRemove(deviceId, out _);
        }
    }
}
