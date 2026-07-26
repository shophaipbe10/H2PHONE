using System.Collections.Concurrent;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class WorkflowCancellationService
    {
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _sources =
            new(StringComparer.OrdinalIgnoreCase);

        public CancellationTokenSource Start(string deviceId)
        {
            CancellationTokenSource source = new();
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
            source.Cancel();
            return true;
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
                .Where(item => !item.Value.IsCancellationRequested)
                .Select(item => item.Key)
                .OrderBy(deviceId => deviceId, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public void Complete(string deviceId, CancellationTokenSource source)
        {
            ((ICollection<KeyValuePair<string, CancellationTokenSource>>)_sources)
                .Remove(new KeyValuePair<string, CancellationTokenSource>(deviceId, source));
            source.Dispose();
        }
    }
}
