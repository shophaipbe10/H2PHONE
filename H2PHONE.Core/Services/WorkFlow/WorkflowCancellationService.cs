using System.Collections.Concurrent;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class WorkflowCancellationService
    {
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _sources =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _stopAfterCycleRequests =
            new(StringComparer.OrdinalIgnoreCase);

        public CancellationTokenSource Start(string deviceId)
        {
            CancellationTokenSource source = new();
            _stopAfterCycleRequests.TryRemove(deviceId, out _);
            _sources.AddOrUpdate(deviceId, source, (_, current) =>
            {
                current.Cancel();
                return source;
            });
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
            source.Dispose();
        }
    }
}
