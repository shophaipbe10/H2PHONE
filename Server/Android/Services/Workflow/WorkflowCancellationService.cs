using System.Collections.Concurrent;

namespace H2.Server.Android.Services.Workflow
{
    public sealed class WorkflowCancellationService
    {
        internal sealed class ExecutionLease : IDisposable
        {
            private readonly WorkflowCancellationService _owner;
            private readonly Guid? _previous;
            private int _disposed;

            internal ExecutionLease(WorkflowCancellationService owner, Guid id, Guid? previous)
            {
                _owner = owner;
                Id = id;
                _previous = previous;
            }

            internal Guid Id { get; }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                    _owner.EndExecution(Id, _previous);
            }
        }

        public sealed record RunningWorkflowInfo(
            string DeviceId,
            string? WorkflowId,
            string? WorkflowName,
            bool IsNamedCycleRuleActive,
            string? WaitingWorkflowName,
            bool IsStopRequested,
            string? CurrentCode,
            string? LoginDate
        );

        private sealed record RunningWorkflowRegistration(
            CancellationTokenSource Source,
            string? WorkflowId,
            string? WorkflowName,
            bool IsNamedCycleRuleActive,
            string? WaitingWorkflowName,
            string? CurrentCode,
            string? LoginDate
        );

        private readonly ConcurrentDictionary<string, CancellationTokenSource> _sources =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, RunningWorkflowRegistration> _runningWorkflows =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _stopAfterCycleRequests =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<Guid, string> _activeExecutions = new();
        private readonly AsyncLocal<Guid?> _currentExecutionId = new();

        internal ExecutionLease BeginExecution(string deviceId)
        {
            Guid id = Guid.NewGuid();
            Guid? previous = _currentExecutionId.Value;
            _activeExecutions[id] = deviceId;
            _currentExecutionId.Value = id;
            return new ExecutionLease(this, id, previous);
        }

        internal Guid? GetCurrentExecutionId() => _currentExecutionId.Value;

        internal IReadOnlyCollection<Guid> GetActiveExecutionIds() => _activeExecutions.Keys.ToArray();

        private void EndExecution(Guid id, Guid? previous)
        {
            _activeExecutions.TryRemove(id, out _);
            if (_currentExecutionId.Value == id) _currentExecutionId.Value = previous;
        }

        public CancellationTokenSource Start(
            string deviceId,
            string? workflowId = null,
            string? workflowName = null,
            string? loginDate = null
        )
        {
            CancellationTokenSource source = new();
            _stopAfterCycleRequests.TryRemove(deviceId, out _);
            _sources.AddOrUpdate(deviceId, source, (_, current) =>
            {
                current.Cancel();
                return source;
            });
            _runningWorkflows[deviceId] = new RunningWorkflowRegistration(
                source,
                workflowId,
                workflowName,
                false,
                null,
                null,
                loginDate
            );
            return source;
        }

        public bool Stop(string deviceId)
        {
            if (!_sources.TryGetValue(deviceId, out CancellationTokenSource? source)) return false;
            lock (source)
            {
                if (source.IsCancellationRequested) return false;
                source.Cancel();
                return true;
            }
        }

        public bool StopAfterCurrentCycle(string deviceId)
        {
            if (!_sources.TryGetValue(deviceId, out CancellationTokenSource? source) ||
                source.IsCancellationRequested)
                return false;

            _stopAfterCycleRequests[deviceId] = source;
            return true;
        }

        public bool ShouldStopAfterCurrentCycle(string deviceId)
        {
            return _sources.TryGetValue(deviceId, out CancellationTokenSource? source) &&
                _stopAfterCycleRequests.TryGetValue(deviceId, out CancellationTokenSource? requestedSource) &&
                ReferenceEquals(source, requestedSource);
        }

        public bool CancelStopAfterCurrentCycle(string deviceId)
        {
            if (!_sources.TryGetValue(deviceId, out CancellationTokenSource? source) ||
                source.IsCancellationRequested)
                return false;

            return ((ICollection<KeyValuePair<string, CancellationTokenSource>>)_stopAfterCycleRequests)
                .Remove(new KeyValuePair<string, CancellationTokenSource>(deviceId, source));
        }

        public CancellationToken GetToken(string deviceId)
        {
            return _sources.TryGetValue(deviceId, out CancellationTokenSource? source)
                ? source.Token
                : CancellationToken.None;
        }

        public IReadOnlyList<string> GetRunningDeviceIds()
        {
            return _sources
                .Select(item => item.Key)
                .OrderBy(deviceId => deviceId, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public IReadOnlyList<RunningWorkflowInfo> GetRunningWorkflows()
        {
            return _runningWorkflows
                .Where(item => _sources.TryGetValue(item.Key, out CancellationTokenSource? source) &&
                    ReferenceEquals(source, item.Value.Source))
                .Select(item => new RunningWorkflowInfo(
                    item.Key,
                    item.Value.WorkflowId,
                    item.Value.WorkflowName,
                    item.Value.IsNamedCycleRuleActive,
                    item.Value.WaitingWorkflowName,
                    item.Value.Source.IsCancellationRequested,
                    item.Value.CurrentCode,
                    item.Value.LoginDate
                ))
                .OrderBy(item => item.DeviceId, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public void SetWaitingWorkflow(string deviceId, string? workflowName)
        {
            while (_runningWorkflows.TryGetValue(deviceId, out RunningWorkflowRegistration? current))
            {
                if (_runningWorkflows.TryUpdate(deviceId, current with { WaitingWorkflowName = workflowName }, current))
                    return;
            }
        }

        public void SetCurrentCode(string deviceId, string? code)
        {
            while (_runningWorkflows.TryGetValue(deviceId, out RunningWorkflowRegistration? current))
            {
                if (!_sources.TryGetValue(deviceId, out CancellationTokenSource? source) ||
                    !ReferenceEquals(source, current.Source))
                    return;

                if (_runningWorkflows.TryUpdate(deviceId, current with { CurrentCode = code }, current))
                    return;
            }
        }

        public void SetLoginDate(string deviceId, string? loginDate)
        {
            while (_runningWorkflows.TryGetValue(deviceId, out RunningWorkflowRegistration? current))
            {
                if (!_sources.TryGetValue(deviceId, out CancellationTokenSource? source) ||
                    !ReferenceEquals(source, current.Source))
                    return;

                if (_runningWorkflows.TryUpdate(deviceId, current with { LoginDate = loginDate }, current))
                    return;
            }
        }

        public bool SetNamedCycleRuleActive(string deviceId, bool isActive)
        {
            while (_runningWorkflows.TryGetValue(deviceId, out RunningWorkflowRegistration? current))
            {
                if (!_sources.TryGetValue(deviceId, out CancellationTokenSource? source) ||
                    !ReferenceEquals(source, current.Source))
                    return false;

                if (_runningWorkflows.TryUpdate(
                    deviceId,
                    current with { IsNamedCycleRuleActive = isActive },
                    current
                ))
                    return true;
            }

            return false;
        }

        public IReadOnlyList<string> GetStopAfterCurrentCycleDeviceIds()
        {
            return _stopAfterCycleRequests
                .Where(item => _sources.TryGetValue(item.Key, out CancellationTokenSource? source) &&
                    ReferenceEquals(source, item.Value))
                .Select(item => item.Key)
                .OrderBy(deviceId => deviceId, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public void Complete(string deviceId, CancellationTokenSource source)
        {
            ((ICollection<KeyValuePair<string, CancellationTokenSource>>)_sources)
                .Remove(new KeyValuePair<string, CancellationTokenSource>(deviceId, source));
            ((ICollection<KeyValuePair<string, CancellationTokenSource>>)_stopAfterCycleRequests)
                .Remove(new KeyValuePair<string, CancellationTokenSource>(deviceId, source));
            if (_runningWorkflows.TryGetValue(deviceId, out RunningWorkflowRegistration? registration) &&
                ReferenceEquals(registration.Source, source))
            {
                ((ICollection<KeyValuePair<string, RunningWorkflowRegistration>>)_runningWorkflows)
                    .Remove(new KeyValuePair<string, RunningWorkflowRegistration>(deviceId, registration));
            }
            source.Dispose();
        }
    }
}
