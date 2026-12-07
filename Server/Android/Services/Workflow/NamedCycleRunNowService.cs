namespace H2.Server.Android.Services.Workflow
{
    public sealed class NamedCycleRunNowService
    {
        private readonly object _sync = new();
        private readonly HashSet<string> _devices = new(StringComparer.OrdinalIgnoreCase);
        private bool _waitingForNextStartedRun;
        private string? _claimedDeviceId;

        public bool IsEnabled
        {
            get { lock (_sync) return _waitingForNextStartedRun || _devices.Count > 0 || _claimedDeviceId != null; }
        }
        public bool IsRequested(string deviceId)
        {
            lock (_sync) return _devices.Contains(deviceId) ||
                string.Equals(_claimedDeviceId, deviceId, StringComparison.OrdinalIgnoreCase);
        }
        public void Request(IEnumerable<string> deviceIds)
        {
            lock (_sync)
            {
                List<string> ids = deviceIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToList();
                _devices.Clear();
                _claimedDeviceId = null;
                _waitingForNextStartedRun = ids.Count == 0;
                foreach (string id in ids) _devices.Add(id);
            }
        }
        public void RegisterStartedDevices(IEnumerable<string> deviceIds)
        {
            lock (_sync)
            {
                if (!_waitingForNextStartedRun) return;
                foreach (string id in deviceIds.Where(id => !string.IsNullOrWhiteSpace(id)))
                    _devices.Add(id);
                _waitingForNextStartedRun = false;
            }
        }
        public bool TryClaim(string deviceId)
        {
            lock (_sync)
            {
                if (string.Equals(_claimedDeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (_claimedDeviceId != null || !_devices.Contains(deviceId)) return false;

                _claimedDeviceId = deviceId;
                _devices.Clear();
                return true;
            }
        }
        public void Complete(string deviceId)
        {
            lock (_sync)
            {
                _devices.Remove(deviceId);
                if (string.Equals(_claimedDeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                    _claimedDeviceId = null;
            }
        }
        public void Clear()
        {
            lock (_sync)
            {
                _devices.Clear();
                _claimedDeviceId = null;
                _waitingForNextStartedRun = false;
            }
        }
    }
}
