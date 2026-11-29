using H2PHONE.Core.Services.WorkFlow;
using Xunit;

namespace H2PHONE.Core.Tests.Services.WorkFlow;

public sealed class WorkflowCancellationPolicyTests
{
    [Fact]
    public void ShouldPropagate_ReturnsFalseForHttpTimeoutWhenWorkflowIsStillRunning()
    {
        using CancellationTokenSource workflowCancellation = new();
        TaskCanceledException httpTimeout = new(
            "The request was canceled due to the configured HttpClient.Timeout of 10 seconds elapsing.");

        bool result = WorkflowCancellationPolicy.ShouldPropagate(
            httpTimeout,
            workflowCancellation.Token);

        Assert.False(result);
    }

    [Fact]
    public void ShouldPropagate_ReturnsTrueWhenWorkflowWasCanceled()
    {
        using CancellationTokenSource workflowCancellation = new();
        workflowCancellation.Cancel();

        bool result = WorkflowCancellationPolicy.ShouldPropagate(
            new OperationCanceledException(workflowCancellation.Token),
            workflowCancellation.Token);

        Assert.True(result);
    }
}
