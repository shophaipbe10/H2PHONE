using H2PHONE.Core.Services.Network;
using Xunit;

namespace H2PHONE.Core.Tests.Services.Network;

public sealed class WifiInternetWatchdogTests
{
    [Fact]
    public async Task Reboots_when_configured_consecutive_failure_threshold_is_reached()
    {
        FakeModemRebootService modem = new();
        WifiInternetWatchdog watchdog = new(modem, new FakeAutoRebootSettings(true));

        WifiInternetFailureResult first =
            await watchdog.RecordFailureAsync("device-1", 2);
        WifiInternetFailureResult second =
            await watchdog.RecordFailureAsync("device-1", 2);

        Assert.Equal(1, first.ConsecutiveFailures);
        Assert.False(first.RebootRequested);
        Assert.Equal(2, second.ConsecutiveFailures);
        Assert.True(second.RebootRequested);
        Assert.Equal(1, modem.CallCount);
    }

    [Fact]
    public async Task Successful_check_resets_the_consecutive_failure_count()
    {
        FakeModemRebootService modem = new();
        WifiInternetWatchdog watchdog = new(modem, new FakeAutoRebootSettings(true));

        await watchdog.RecordFailureAsync("device-1", 2);
        watchdog.RecordSuccess("device-1");
        WifiInternetFailureResult next =
            await watchdog.RecordFailureAsync("device-1", 2);

        Assert.Equal(1, next.ConsecutiveFailures);
        Assert.False(next.RebootRequested);
        Assert.Equal(0, modem.CallCount);
    }

    [Fact]
    public async Task Counts_are_isolated_by_device()
    {
        FakeModemRebootService modem = new();
        WifiInternetWatchdog watchdog = new(modem, new FakeAutoRebootSettings(true));

        await watchdog.RecordFailureAsync("device-1", 2);
        WifiInternetFailureResult otherDevice =
            await watchdog.RecordFailureAsync("device-2", 2);

        Assert.Equal(1, otherDevice.ConsecutiveFailures);
        Assert.False(otherDevice.RebootRequested);
        Assert.Equal(0, modem.CallCount);
    }

    [Fact]
    public async Task Cooldown_or_concurrent_reboot_result_starts_a_new_failure_window()
    {
        FakeModemRebootService modem = new()
        {
            Result = new(
                ModemRebootStatus.CooldownActive,
                "Modem đang trong thời gian chờ"
            )
        };
        WifiInternetWatchdog watchdog = new(modem, new FakeAutoRebootSettings(true));

        await watchdog.RecordFailureAsync("device-1", 2);
        await watchdog.RecordFailureAsync("device-1", 2);
        WifiInternetFailureResult next =
            await watchdog.RecordFailureAsync("device-1", 2);

        Assert.Equal(1, next.ConsecutiveFailures);
        Assert.False(next.RebootRequested);
        Assert.Equal(1, modem.CallCount);
    }

    [Fact]
    public async Task Disabled_global_switch_blocks_reboot_and_resets_failure_window()
    {
        FakeModemRebootService modem = new();
        WifiInternetWatchdog watchdog = new(
            modem,
            new FakeAutoRebootSettings(false)
        );

        await watchdog.RecordFailureAsync("device-1", 2);
        WifiInternetFailureResult blocked =
            await watchdog.RecordFailureAsync("device-1", 2);
        WifiInternetFailureResult next =
            await watchdog.RecordFailureAsync("device-1", 2);

        Assert.True(blocked.RebootRequested);
        Assert.Equal(ModemRebootStatus.Disabled, blocked.RebootResult?.Status);
        Assert.Equal(0, modem.CallCount);
        Assert.Equal(1, next.ConsecutiveFailures);
    }

    private sealed class FakeAutoRebootSettings(bool isEnabled)
        : IModemAutoRebootSettings
    {
        public bool IsEnabled { get; private set; } = isEnabled;

        public void SetEnabled(bool enabled)
        {
            IsEnabled = enabled;
        }
    }

    private sealed class FakeModemRebootService : IModemRebootService
    {
        public int CallCount { get; private set; }

        public ModemRebootResult Result { get; set; } = new(
            ModemRebootStatus.Success,
            "Đã reboot"
        );

        public Task<ModemRebootResult> RebootAsync(
            CancellationToken cancellationToken = default
        )
        {
            CallCount++;
            return Task.FromResult(Result);
        }
    }
}
