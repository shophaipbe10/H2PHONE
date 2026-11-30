using H2PHONE.Core.Services.Android;
using Xunit;

namespace H2PHONE.Core.Tests.Services.Android;

public sealed class AdbUnauthorizedStateTests
{
    [Theory]
    [InlineData("serial-a\tunauthorized", true)]
    [InlineData("serial-a unauthorized product:test", true)]
    [InlineData("serial-a\tdevice", false)]
    [InlineData("serial-a\toffline", false)]
    public void ParserRecognizesOnlyUnauthorizedState(string line, bool expected)
    {
        Assert.Equal(expected, AdbDeviceStateParser.IsUnauthorized(line));
    }

    [Fact]
    public void PolicyRequestsOnceUntilUnauthorizedClears()
    {
        UnauthorizedAdbRecoveryPolicy policy = new();

        Assert.True(policy.Observe(hasUnauthorized: true));
        Assert.False(policy.Observe(hasUnauthorized: true));
        Assert.False(policy.Observe(hasUnauthorized: false));
        Assert.True(policy.Observe(hasUnauthorized: true));
    }
}
