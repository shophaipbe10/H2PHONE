using H2PHONE.Core.Services.Box;
using Xunit;

namespace H2PHONE.Core.Tests.Services.Box;

public sealed class BoxAdbOrderMapperTests
{
    [Fact]
    public void FindMissingOrdinal_ReturnsOriginalAdbPosition()
    {
        string[] baseline = ["device-a", "device-b", "device-c"];

        int? result = BoxAdbOrderMapper.FindMissingOrdinal(baseline, ["device-a", "device-c"]);

        Assert.Equal(2, result);
    }

    [Fact]
    public void FindMissingOrdinal_ReturnsNullWhenResultIsAmbiguous()
    {
        string[] baseline = ["device-a", "device-b", "device-c"];

        int? result = BoxAdbOrderMapper.FindMissingOrdinal(baseline, ["device-c"]);

        Assert.Null(result);
    }

    [Fact]
    public void FindSingleMissingDevice_FindsNextDeviceAfterEarlierPortsStayOff()
    {
        string[] devicesBeforeTurningOffPort = ["device-b", "device-c"];

        string? result = BoxAdbOrderMapper.FindSingleMissingDevice(
            devicesBeforeTurningOffPort,
            ["device-b"]
        );

        Assert.Equal("device-c", result);
    }

    [Fact]
    public void IsModeChangeAccepted_AcceptsUsbResultCode()
    {
        Assert.True(BoxAdbOrderMapper.IsModeChangeAccepted(1));
    }

    [Fact]
    public void ScanProgress_ReportsCompletedChannelPercentage()
    {
        BoxScanProgress progress = BoxScanProgress.Create(true, 3, 8, [2, null]);

        Assert.Equal(38, progress.Percent);
        Assert.Equal([2, null], progress.AdbOrdinals);
    }
}
