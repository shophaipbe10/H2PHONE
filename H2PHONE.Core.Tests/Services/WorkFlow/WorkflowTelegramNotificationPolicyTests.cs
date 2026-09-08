using H2PHONE.Core.Services.WorkFlow;
using Xunit;

namespace H2PHONE.Core.Tests.Services.WorkFlow;

public sealed class WorkflowTelegramNotificationPolicyTests
{
    [Fact]
    public void Does_not_send_node_error_when_wifi_reboot_notification_was_sent()
    {
        WifiInternetUnavailableException exception = new(
            "Mất Internet (2/2)",
            new Exception("probe failed"),
            modemNotificationSent: true
        );

        bool shouldSend = WorkflowTelegramNotificationPolicy.ShouldSendNodeError(
            notifyTelegramOnError: true,
            exception
        );

        Assert.False(shouldSend);
    }

    [Fact]
    public void Sends_first_wifi_failure_when_no_modem_notification_was_sent()
    {
        WifiInternetUnavailableException exception = new(
            "Mất Internet (1/2)",
            new Exception("probe failed"),
            modemNotificationSent: false
        );

        bool shouldSend = WorkflowTelegramNotificationPolicy.ShouldSendNodeError(
            notifyTelegramOnError: true,
            exception
        );

        Assert.True(shouldSend);
    }
}
