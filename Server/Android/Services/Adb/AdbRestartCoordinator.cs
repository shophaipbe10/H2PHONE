using H2.Server.Android.Services.Workflow;

namespace H2.Server.Android.Services.Adb;

public sealed class AdbRestartCoordinator
{
    private sealed class PendingRestart(IReadOnlyCollection<Guid> participants)
    {
        public HashSet<Guid> Participants { get; } = participants.ToHashSet();
        public HashSet<Guid> Waiting { get; } = new();
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly object _sync = new();
    private readonly WorkflowCancellationService _workflows;
    private readonly IAdbServerController _server;
    private readonly TimeSpan _maximumWait;
    private readonly TimeSpan _pollInterval;
    private PendingRestart? _pending;

    public AdbRestartCoordinator(
        WorkflowCancellationService workflows,
        IAdbServerController server
    ) : this(workflows, server, TimeSpan.FromMinutes(2), TimeSpan.FromMilliseconds(250))
    {
    }

    internal AdbRestartCoordinator(
        WorkflowCancellationService workflows,
        IAdbServerController server,
        TimeSpan maximumWait,
        TimeSpan pollInterval
    )
    {
        _workflows = workflows;
        _server = server;
        _maximumWait = maximumWait;
        _pollInterval = pollInterval;
    }

    public bool IsPending
    {
        get { lock (_sync) return _pending != null; }
    }

    public Task RequestRestartAsync(CancellationToken cancellationToken)
    {
        PendingRestart pending;
        lock (_sync)
        {
            if (_pending != null) return _pending.Completion.Task;
            pending = new PendingRestart(_workflows.GetActiveExecutionIds());
            _pending = pending;
        }

        _ = RunRestartAsync(pending, cancellationToken);
        return pending.Completion.Task;
    }

    public async Task WaitAtCycleBoundaryAsync(string deviceId, CancellationToken cancellationToken)
    {
        Guid? executionId = _workflows.GetCurrentExecutionId();
        if (!executionId.HasValue) return;
        await WaitAtCycleBoundaryAsync(executionId.Value, cancellationToken).ConfigureAwait(false);
    }

    internal async Task WaitAtCycleBoundaryAsync(Guid executionId, CancellationToken cancellationToken)
    {
        Task completion;
        lock (_sync)
        {
            if (_pending == null) return;
            _pending.Participants.Add(executionId);
            _pending.Waiting.Add(executionId);
            completion = _pending.Completion.Task;
        }

        await completion.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task RunRestartAsync(PendingRestart pending, CancellationToken cancellationToken)
    {
        try
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow + _maximumWait;
            while (!ReadyToRestart(pending) && DateTimeOffset.UtcNow < deadline)
                await Task.Delay(_pollInterval, cancellationToken).ConfigureAwait(false);

            await _server.RestartAsync(cancellationToken).ConfigureAwait(false);
            pending.Completion.TrySetResult();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            pending.Completion.TrySetCanceled(cancellationToken);
        }
        catch (Exception error)
        {
            pending.Completion.TrySetException(error);
        }
        finally
        {
            lock (_sync)
            {
                if (ReferenceEquals(_pending, pending)) _pending = null;
            }
        }
    }

    private bool ReadyToRestart(PendingRestart pending)
    {
        HashSet<Guid> running = _workflows.GetActiveExecutionIds().ToHashSet();
        lock (_sync)
        {
            return pending.Participants.All(executionId =>
                pending.Waiting.Contains(executionId) || !running.Contains(executionId));
        }
    }
}
