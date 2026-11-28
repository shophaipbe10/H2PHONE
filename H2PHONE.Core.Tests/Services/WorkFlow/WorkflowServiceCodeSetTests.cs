using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Services.WorkFlow;
using Xunit;

namespace H2PHONE.Core.Tests.Services.WorkFlow;

public sealed class WorkflowServiceCodeSetTests
{
    [Fact]
    public void ResolveSelectedCodeSet_UsesSelectedIdInsteadOfAutoLoginName()
    {
        CodeSetConfig selected = new() { Id = "login-codes", Name = "LOGIN" };
        ProviderConfig provider = new()
        {
            CodeConfigs =
            [
                new CodeSetConfig { Id = "other-codes", Name = "AUTO LOGIN" },
                selected
            ]
        };
        WorkflowCycleConfig cycle = new() { CodeConfigId = "LOGIN-CODES" };

        CodeSetConfig result = WorkflowService.ResolveSelectedCodeSet(cycle, provider);

        Assert.Same(selected, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("missing-codes")]
    public void ResolveSelectedCodeSet_RejectsMissingSelection(string? codeConfigId)
    {
        ProviderConfig provider = new()
        {
            CodeConfigs = [new CodeSetConfig { Id = "available-codes", Name = "LOGIN" }]
        };
        WorkflowCycleConfig cycle = new() { CodeConfigId = codeConfigId };

        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            WorkflowService.ResolveSelectedCodeSet(cycle, provider));

        Assert.Contains("Không tìm thấy bộ code mặc định đã chọn", error.Message);
    }

    [Fact]
    public void ResolveSelectedCodeSet_RejectsBlankSelectionWhenProviderContainsBlankId()
    {
        ProviderConfig provider = new()
        {
            CodeConfigs = [new CodeSetConfig { Id = "", Name = "LOGIN" }]
        };
        WorkflowCycleConfig cycle = new() { CodeConfigId = "" };

        ArgumentException error = Assert.Throws<ArgumentException>(() =>
            WorkflowService.ResolveSelectedCodeSet(cycle, provider));

        Assert.Contains("Không tìm thấy bộ code mặc định đã chọn", error.Message);
    }
}
