using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Runtime.Versioning;
using H2.Server.Android.Services.Adb;

namespace H2.Server.Android.Services.Box;

public sealed record BoxStatus(bool Connected, string? PortName, int[] Channels, bool[] BoardPresent, int?[] AdbOrdinals,
    float? Temperature, float? Voltage, int? FanSpeed, int? DefaultMode);
public sealed record BoxLog(DateTimeOffset Time, string Message, string Level);
public sealed record BoxScanProgress(bool Running, int Completed, int Total, int Percent, int?[] AdbOrdinals)
{
    public static BoxScanProgress Create(bool running, int completed, int total, int?[] adbOrdinals) =>
        new(running, completed, total, total == 0 ? (running ? 0 : 100) : (int)Math.Round(completed * 100d / total), adbOrdinals);
}

public sealed class BoxControlService : IDisposable
{
    private readonly object _sync = new();
    private WindowsSerialPort? _port;
    private string? _portName;
    private int[] _channels = Enumerable.Repeat(-1, BoxProtocol.ChannelCount).ToArray();
    private bool[] _boardPresent = new bool[BoxProtocol.ChannelCount];
    private int?[] _adbOrdinals = new int?[BoxProtocol.ChannelCount];
    private float? _temperature;
    private float? _voltage;
    private int? _fanSpeed;
    private int? _defaultMode;
    private readonly List<BoxLog> _logs = [];
    private readonly List<byte> _readBuffer = [];
    private int _scanRunning;
    private int _scanCompleted;
    private int _scanTotal;

    public IReadOnlyList<string> GetPorts()
    {
        if (!OperatingSystem.IsWindows()) return [];
        return GetWindowsPorts();
    }

    [SupportedOSPlatform("windows")]
    private static IReadOnlyList<string> GetWindowsPorts()
    {
        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM");
        return key?.GetValueNames().Select(name => key.GetValue(name)?.ToString())
            .Where(name => name != null).Cast<string>()
            .OrderBy(name => int.TryParse(name.AsSpan(3), out int number) ? number : int.MaxValue)
            .ToArray() ?? [];
    }

    public BoxStatus GetStatus()
    {
        lock (_sync) return Snapshot();
    }

    public BoxScanProgress GetScanProgress() => BoxScanProgress.Create(
        Volatile.Read(ref _scanRunning) == 1,
        Volatile.Read(ref _scanCompleted),
        Volatile.Read(ref _scanTotal),
        _adbOrdinals.ToArray()
    );

    public IReadOnlyList<BoxLog> GetLogs()
    {
        lock (_sync) return _logs.ToArray();
    }

    public void ClearLogs()
    {
        lock (_sync) _logs.Clear();
    }

    private void AddLog(string message, string level = "info")
    {
        _logs.Add(new BoxLog(DateTimeOffset.Now, message, level));
        if (_logs.Count > 200) _logs.RemoveAt(0);
    }

    public BoxStatus Connect(string portName)
    {
        if (!Regex.IsMatch(portName, @"^COM\d{1,3}$", RegexOptions.IgnoreCase))
            throw new ArgumentException("Cổng COM không hợp lệ.");
        lock (_sync)
        {
            DisconnectCore();
            _port = new WindowsSerialPort(portName.ToUpperInvariant());
            _portName = portName.ToUpperInvariant();
            try
            {
                Send(2); // RunUART
                RefreshCore();
                AddLog($"Đã kết nối BOX qua {_portName}.", "success");
                return Snapshot();
            }
            catch (Exception error)
            {
                if (_logs.Count > 0 && _logs[^1].Level == "error" && _logs[^1].Message == error.Message)
                    _logs.RemoveAt(_logs.Count - 1);
                AddLog($"Kết nối {portName} thất bại: {error.Message}", "error");
                DisconnectCore();
                throw;
            }
        }
    }

    public BoxStatus Disconnect()
    {
        lock (_sync)
        {
            if (_port != null)
            {
                try { Send(3); } catch { /* Port may already be disconnected. */ }
            }
            DisconnectCore();
            AddLog("Đã ngắt kết nối BOX.");
            return Snapshot();
        }
    }

    public BoxStatus Refresh()
    {
        lock (_sync)
        {
            RefreshCore();
            return Snapshot();
        }
    }

    public void ReadNotifications()
    {
        lock (_sync)
        {
            if (_port == null) return;
            try
            {
                byte[] chunk = new byte[256];
                int count = _port.Read(chunk);
                if (count > 0) _readBuffer.AddRange(chunk.AsSpan(0, count).ToArray());
                while (BoxProtocol.TryTakeFrame(_readBuffer, out byte[] frame))
                    ApplyTelemetry(frame);
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or IOException)
            {
                AddLog($"Mất kết nối BOX: {error.Message}", "error");
                DisconnectCore();
            }
        }
    }

    public BoxStatus SetMode(int? channel, int mode)
    {
        if (mode is < 0 or > 2) throw new ArgumentException("Chế độ BOX không hợp lệ.");
        ValidateChannel(channel);
        lock (_sync)
        {
            byte[] response = channel.HasValue
                ? Send(14, (byte)(channel.Value - 1), (byte)mode)
                : Send(15, [(byte)mode, .. new byte[BoxProtocol.ChannelCount]]);
            int result = response.Length > 7 ? response[7] : -1;
            if (!BoxAdbOrderMapper.IsModeChangeAccepted(result)) throw new InvalidOperationException($"BOX từ chối chuyển chế độ (mã {result}).");
            if (BoxAdbOrderMapper.IsModeChangeAccepted(result))
            {
                if (channel.HasValue) _channels[channel.Value - 1] = response.Length > 9 ? response[9] : mode;
                else Array.Fill(_channels, mode);
                AddLog($"Đã chuyển {(channel.HasValue ? $"cổng {channel:00}" : "tất cả cổng")} sang {ModeName(mode)}.", "success");
            }
            return Snapshot();
        }
    }

    public BoxStatus ScanAdbOrder()
    {
        lock (_sync)
        {
            if (_port == null) throw new InvalidOperationException("Chưa kết nối BOX.");

            string[] baseline = AdbService.GetActiveAdbDeviceIds();
            Array.Fill(_adbOrdinals, null);
            int[] candidates = Enumerable.Range(0, BoxProtocol.ChannelCount)
                .Where(index => _boardPresent[index] && _channels[index] == 1)
                .ToArray();
            Volatile.Write(ref _scanCompleted, 0);
            Volatile.Write(ref _scanTotal, candidates.Length);
            Volatile.Write(ref _scanRunning, 1);

            try
            {
                string[] devicesBefore = baseline;
                foreach (int index in candidates)
                {
                    int channel = index + 1;
                    SetMode(channel, 0);
                    DateTime deadline = DateTime.UtcNow.AddSeconds(5);
                    while (DateTime.UtcNow < deadline)
                    {
                        string[] current = AdbService.GetActiveAdbDeviceIds();
                        string? missingDevice = BoxAdbOrderMapper.FindSingleMissingDevice(devicesBefore, current);
                        if (missingDevice != null)
                        {
                            _adbOrdinals[index] = Array.FindIndex(baseline, deviceId =>
                                string.Equals(deviceId, missingDevice, StringComparison.OrdinalIgnoreCase)
                            ) + 1;
                            devicesBefore = current;
                            break;
                        }
                        if (current.Length < devicesBefore.Length - 1)
                            throw new InvalidOperationException($"Cổng {channel:00} làm mất nhiều thiết bị ADB cùng lúc.");
                        Thread.Sleep(250);
                    }
                    Interlocked.Increment(ref _scanCompleted);
                }

                AddLog("Đã dò xong thứ tự ADB. Các cổng đã dò đang giữ ở chế độ Tắt.", "success");
                return Snapshot();
            }
            finally
            {
                Volatile.Write(ref _scanRunning, 0);
            }
        }
    }

    public BoxStatus Reboot(int? channel)
    {
        ValidateChannel(channel);
        lock (_sync)
        {
            byte[] response = channel.HasValue
                ? Send(16, (byte)(channel.Value - 1))
                : Send(17, new byte[BoxProtocol.ChannelCount]);
            int result = response.Length > 7 ? response[7] : -1;
            if (result != 0) throw new InvalidOperationException($"BOX từ chối khởi động lại (mã {result}).");
            AddLog($"Đã khởi động lại {(channel.HasValue ? $"cổng {channel:00}" : "tất cả cổng")}.", "success");
            return Snapshot();
        }
    }

    public BoxStatus SetFanSpeed(int speed)
    {
        if (speed is < 1 or > 3) throw new ArgumentException("Tốc độ quạt không hợp lệ.");
        lock (_sync)
        {
            byte[] response = Send(11, (byte)speed);
            if (response.Length <= 7 || response[7] != 0) throw new InvalidOperationException("BOX từ chối đổi tốc độ quạt.");
            _fanSpeed = speed;
            AddLog($"Đã đặt tốc độ quạt: {speed}.", "success");
            return Snapshot();
        }
    }

    public BoxStatus SetDefaultMode(int mode)
    {
        if (mode is < 0 or > 2) throw new ArgumentException("Chế độ khởi động không hợp lệ.");
        lock (_sync)
        {
            byte[] response = Send(9, (byte)mode);
            if (response.Length <= 7 || response[7] != 0) throw new InvalidOperationException("BOX từ chối đổi chế độ khởi động.");
            _defaultMode = mode;
            AddLog($"Đã đặt chế độ khởi động: {ModeName(mode)}.", "success");
            return Snapshot();
        }
    }

    private static string ModeName(int mode) => mode switch { 1 => "USB", 2 => "OTG", _ => "Tắt" };

    private static void ValidateChannel(int? channel)
    {
        if (channel.HasValue && channel.Value is < 1 or > BoxProtocol.ChannelCount)
            throw new ArgumentException("Kênh BOX phải từ 01 đến 20.");
    }

    private void RefreshCore()
    {
        byte[] response = Send(7);
        _channels = BoxProtocol.ReadModes(response);
        _boardPresent = BoxProtocol.ReadBoardPresence(response);
        _fanSpeed = BoxProtocol.ReadFanSpeed(response);
        _defaultMode = BoxProtocol.ReadDefaultMode(response);
    }

    private byte[] Send(byte command, params byte[] payload)
    {
        WindowsSerialPort port = _port ?? throw new InvalidOperationException("Chưa kết nối BOX.");
        port.Write(BoxProtocol.Request(command, payload));
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        byte[] chunk = new byte[256];
        while (DateTime.UtcNow < deadline)
        {
            while (BoxProtocol.TryTakeFrame(_readBuffer, out byte[] response))
            {
                if (ApplyTelemetry(response)) continue;
                if (response[4] != 1 || response[5] != command) continue;
                if (response[6] != 0)
                {
                    AddLog($"BOX báo lỗi lệnh {command} (mã {response[6]}).", "error");
                    throw new InvalidOperationException($"BOX báo lỗi lệnh {command} (mã {response[6]}).");
                }
                return response;
            }
            int count = port.Read(chunk);
            if (count > 0) _readBuffer.AddRange(chunk.AsSpan(0, count).ToArray());
        }
        AddLog($"BOX không phản hồi lệnh {command}.", "error");
        throw new TimeoutException($"BOX không phản hồi lệnh {command}.");
    }

    private bool ApplyTelemetry(byte[] frame)
    {
        if (!BoxProtocol.TryReadTelemetry(frame, out float temperature, out float voltage, out bool[] boards))
            return false;
        _temperature = temperature;
        _voltage = voltage;
        _boardPresent = boards;
        return true;
    }

    private BoxStatus Snapshot() => new(_port != null, _portName, _channels.ToArray(), _boardPresent.ToArray(), _adbOrdinals.ToArray(),
        _temperature, _voltage, _fanSpeed, _defaultMode);

    private void DisconnectCore()
    {
        _port?.Dispose();
        _port = null;
        _portName = null;
        _channels = Enumerable.Repeat(-1, BoxProtocol.ChannelCount).ToArray();
        _boardPresent = new bool[BoxProtocol.ChannelCount];
        _adbOrdinals = new int?[BoxProtocol.ChannelCount];
        _temperature = null;
        _voltage = null;
        _fanSpeed = null;
        _defaultMode = null;
        _readBuffer.Clear();
    }

    public void Dispose() { lock (_sync) DisconnectCore(); }
}
