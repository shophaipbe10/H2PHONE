using H2PHONE.Core.Services.Android;
using H2PHONE.Core.Services.WorkFlow;
using Xunit;

namespace H2PHONE.Core.Tests.Services.Android;

public sealed class AdbRestartCoordinatorTests
{
    [Fact]
    public async Task RestartWaitsUntilEveryRunningWorkflowReachesBoundary()
    {
        WorkflowCancellationService workflows = new();
        using CancellationTokenSource first = workflows.Start("device-a");
        using CancellationTokenSource second = workflows.Start("device-b");
        using WorkflowCancellationService.ExecutionLease firstExecution = workflows.BeginExecution("device-a");
        using WorkflowCancellationService.ExecutionLease secondExecution = workflows.BeginExecution("device-b");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(5));

        Task restart = coordinator.RequestRestartAsync(CancellationToken.None);
        Task firstWait = coordinator.WaitAtCycleBoundaryAsync(firstExecution.Id, CancellationToken.None);
        await Task.Delay(30);

        Assert.Equal(0, server.RestartCount);
        Assert.False(firstWait.IsCompleted);

        Task secondWait = coordinator.WaitAtCycleBoundaryAsync(secondExecution.Id, CancellationToken.None);
        await Task.WhenAll(restart, firstWait, secondWait);

        Assert.Equal(1, server.RestartCount);
        Assert.False(coordinator.IsPending);
    }

    [Fact]
    public async Task FinishedWorkflowDoesNotBlockRestart()
    {
        WorkflowCancellationService workflows = new();
        CancellationTokenSource first = workflows.Start("device-a");
        CancellationTokenSource second = workflows.Start("device-b");
        using WorkflowCancellationService.ExecutionLease firstExecution = workflows.BeginExecution("device-a");
        WorkflowCancellationService.ExecutionLease secondExecution = workflows.BeginExecution("device-b");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(5));

        Task restart = coordinator.RequestRestartAsync(CancellationToken.None);
        Task firstWait = coordinator.WaitAtCycleBoundaryAsync(firstExecution.Id, CancellationToken.None);
        secondExecution.Dispose();
        workflows.Complete("device-b", second);

        await Task.WhenAll(restart, firstWait);

        Assert.Equal(1, server.RestartCount);
        workflows.Complete("device-a", first);
    }

    [Fact]
    public async Task DuplicateRequestSharesOneRestart()
    {
        WorkflowCancellationService workflows = new();
        using CancellationTokenSource source = workflows.Start("device-a");
        using WorkflowCancellationService.ExecutionLease execution = workflows.BeginExecution("device-a");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(5));

        Task firstRequest = coordinator.RequestRestartAsync(CancellationToken.None);
        Task secondRequest = coordinator.RequestRestartAsync(CancellationToken.None);
        Task boundary = coordinator.WaitAtCycleBoundaryAsync(execution.Id, CancellationToken.None);

        await Task.WhenAll(firstRequest, secondRequest, boundary);

        Assert.Equal(1, server.RestartCount);
    }

    [Fact]
    public async Task BoundaryCancellationDoesNotCancelSharedRestart()
    {
        WorkflowCancellationService workflows = new();
        CancellationTokenSource first = workflows.Start("device-a");
        CancellationTokenSource second = workflows.Start("device-b");
        WorkflowCancellationService.ExecutionLease firstExecution = workflows.BeginExecution("device-a");
        using WorkflowCancellationService.ExecutionLease secondExecution = workflows.BeginExecution("device-b");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(5));
        using CancellationTokenSource boundaryCancellation = new();

        Task restart = coordinator.RequestRestartAsync(CancellationToken.None);
        Task canceledWait = coordinator.WaitAtCycleBoundaryAsync(firstExecution.Id, boundaryCancellation.Token);
        boundaryCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledWait);
        firstExecution.Dispose();
        workflows.Complete("device-a", first);
        Task secondWait = coordinator.WaitAtCycleBoundaryAsync(secondExecution.Id, CancellationToken.None);

        await Task.WhenAll(restart, secondWait);

        Assert.Equal(1, server.RestartCount);
        workflows.Complete("device-b", second);
    }

    [Fact]
    public async Task TimeoutRestartsWhenWorkflowNeverReachesBoundary()
    {
        WorkflowCancellationService workflows = new();
        using CancellationTokenSource source = workflows.Start("device-a");
        using WorkflowCancellationService.ExecutionLease execution = workflows.BeginExecution("device-a");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromMilliseconds(40), TimeSpan.FromMilliseconds(5));

        await coordinator.RequestRestartAsync(CancellationToken.None);

        Assert.Equal(1, server.RestartCount);
    }

    [Fact]
    public async Task QueuedSequentialWorkflowDoesNotBlockExecutingWorkflow()
    {
        WorkflowCancellationService workflows = new();
        using CancellationTokenSource executing = workflows.Start("device-a");
        using CancellationTokenSource queued = workflows.Start("device-b");
        using WorkflowCancellationService.ExecutionLease execution = workflows.BeginExecution("device-a");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(5));

        Task restart = coordinator.RequestRestartAsync(CancellationToken.None);
        Task boundary = coordinator.WaitAtCycleBoundaryAsync(execution.Id, CancellationToken.None);

        await Task.WhenAll(restart, boundary);

        Assert.Equal(1, server.RestartCount);
    }

    [Fact]
    public async Task ReplacementWorkflowCannotReleasePredecessorBySharingDeviceId()
    {
        WorkflowCancellationService workflows = new();
        using CancellationTokenSource source = workflows.Start("device-a");
        WorkflowCancellationService.ExecutionLease predecessor = workflows.BeginExecution("device-a");
        using WorkflowCancellationService.ExecutionLease replacement = workflows.BeginExecution("device-a");
        FakeAdbServerController server = new();
        AdbRestartCoordinator coordinator = new(workflows, server, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(5));

        Task restart = coordinator.RequestRestartAsync(CancellationToken.None);
        Task replacementWait = coordinator.WaitAtCycleBoundaryAsync(replacement.Id, CancellationToken.None);
        await Task.Delay(30);

        Assert.Equal(0, server.RestartCount);

        predecessor.Dispose();
        await Task.WhenAll(restart, replacementWait);

        Assert.Equal(1, server.RestartCount);
    }

    private sealed class FakeAdbServerController : IAdbServerController
    {
        public int RestartCount { get; private set; }

        public Task RestartAsync(CancellationToken cancellationToken)
        {
            RestartCount++;
            return Task.CompletedTask;
        }
    }
}

