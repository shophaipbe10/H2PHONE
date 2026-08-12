using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using H2PHONE.Core.Services.Android;

namespace H2PHONE.Server.Services.Devices;

public sealed class DeviceMirrorService
{
    private const string Version = "4.1";
    private static readonly HashSet<string> AllowedKeyCodes = new(StringComparer.Ordinal)
    {
        "KEYCODE_BACK", "KEYCODE_HOME", "KEYCODE_APP_SWITCH", "KEYCODE_ENTER", "KEYCODE_DEL",
        "KEYCODE_FORWARD_DEL", "KEYCODE_TAB", "KEYCODE_ESCAPE", "KEYCODE_SPACE",
        "KEYCODE_DPAD_UP", "KEYCODE_DPAD_DOWN", "KEYCODE_DPAD_LEFT", "KEYCODE_DPAD_RIGHT"
    };
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _active = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ScrcpyControlChannel> _controlChannels = new(StringComparer.OrdinalIgnoreCase);

    public async Task StreamAsync(string serial, WebSocket webSocket, int maxSize, int maxFps, CancellationToken cancellationToken)
    {
        using CancellationTokenSource sessionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        while (true)
        {
            if (_active.TryGetValue(serial, out CancellationTokenSource? previousSession))
            {
                if (!_active.TryUpdate(serial, sessionCancellation, previousSession)) continue;
                previousSession.Cancel();
                break;
            }

            if (_active.TryAdd(serial, sessionCancellation)) break;
        }
        CancellationToken sessionToken = sessionCancellation.Token;

        int port = GetFreePort();
        string scid = Random.Shared.Next(1, int.MaxValue).ToString("x8");
        Process? server = null;
        StringBuilder serverLog = new();
        try
        {
            await RunAdbAsync(serial, ["push", ServerPath, "/data/local/tmp/h2phone-scrcpy-4.1.jar"], sessionToken);
            await SendControlSizeAsync(serial, webSocket, sessionToken);
            await RunAdbAsync(serial, ["forward", $"tcp:{port}", $"localabstract:scrcpy_{scid}"], sessionToken);
            server = StartServer(serial, scid, maxSize, maxFps, serverLog);
            await Task.Delay(500, sessionToken);
            await ConnectAndForwardAsync(serial, port, webSocket, sessionToken);
        }
        catch (Exception error) when (!sessionToken.IsCancellationRequested)
        {
            if (webSocket.State == WebSocketState.Open)
            {
                string detail = serverLog.ToString().Trim();
                string message = detail.Length > 0
                    ? $"{error.Message} | scrcpy: {detail}"
                    : server is { HasExited: true }
                        ? $"{error.Message} | scrcpy exit code {server.ExitCode}"
                        : error.Message;
                byte[] json = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { type = "error", message }));
                await webSocket.SendAsync(json, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        finally
        {
            if (server is { HasExited: false }) try { server.Kill(true); } catch { }
            server?.Dispose();
            try { await RunAdbAsync(serial, ["forward", "--remove", $"tcp:{port}"], CancellationToken.None); } catch { }
            ((ICollection<KeyValuePair<string, CancellationTokenSource>>)_active)
                .Remove(new KeyValuePair<string, CancellationTokenSource>(serial, sessionCancellation));
        }
    }

    public Task ControlAsync(string serial, string action, int x, int y, int x2, int y2, int duration, string keyCode, string text, CancellationToken cancellationToken) =>
        action.ToLowerInvariant() switch
        {
            "tap" => RunAdbAsync(serial, ["shell", "input", "tap", x.ToString(), y.ToString()], cancellationToken),
            "double_tap" => RunDoubleTapAsync(serial, x, y, cancellationToken),
            "swipe" => RunAdbAsync(serial, ["shell", "input", "swipe", x.ToString(), y.ToString(), x2.ToString(), y2.ToString(), Math.Clamp(duration, 50, 5000).ToString()], cancellationToken),
            "key" when AllowedKeyCodes.Contains(keyCode) => RunAdbAsync(serial, ["shell", "input", "keyevent", keyCode], cancellationToken),
            "typing_key" when IsAsciiLetter(text) => SendTypingKeyAsync(serial, text[0], cancellationToken),
            "text" when !string.IsNullOrEmpty(text) && text.Length <= 64 => SendTextAsync(serial, text, cancellationToken),
            _ => throw new ArgumentException("Thao tác điều khiển không hợp lệ.")
        };

    private static bool IsAsciiLetter(string text) =>
        text.Length == 1 && ((text[0] >= 'a' && text[0] <= 'z') || (text[0] >= 'A' && text[0] <= 'Z'));

    private async Task SendTypingKeyAsync(string serial, char character, CancellationToken cancellationToken)
    {
        if (!_controlChannels.TryGetValue(serial, out ScrcpyControlChannel? channel))
            throw new InvalidOperationException("Kênh điều khiển màn hình chưa sẵn sàng.");

        int androidKeyCode = char.ToUpperInvariant(character) - 'A' + 29;
        uint metaState = char.IsUpper(character) ? 1u : 0u; // META_SHIFT_ON
        byte[] message = new byte[14];
        message[0] = 0; // TYPE_INJECT_KEYCODE
        BinaryPrimitives.WriteInt32BigEndian(message.AsSpan(2, 4), androidKeyCode);
        BinaryPrimitives.WriteUInt32BigEndian(message.AsSpan(10, 4), metaState);

        await channel.WriteLock.WaitAsync(cancellationToken);
        try
        {
            message[1] = 0; // ACTION_DOWN
            await channel.Stream.WriteAsync(message, cancellationToken);
            message[1] = 1; // ACTION_UP
            await channel.Stream.WriteAsync(message, cancellationToken);
            await channel.Stream.FlushAsync(cancellationToken);
        }
        finally
        {
            channel.WriteLock.Release();
        }
    }

    private async Task SendTextAsync(string serial, string text, CancellationToken cancellationToken)
    {
        if (!_controlChannels.TryGetValue(serial, out ScrcpyControlChannel? channel))
        {
            await RunTextAsync(serial, text, cancellationToken);
            return;
        }

        byte[] utf8Text = Encoding.UTF8.GetBytes(text);
        bool requiresUnicodePaste = text.Any(character => character > 127);
        byte[] message;
        if (requiresUnicodePaste)
        {
            message = new byte[14 + utf8Text.Length];
            message[0] = 9; // TYPE_SET_CLIPBOARD
            BinaryPrimitives.WriteUInt64BigEndian(message.AsSpan(1, 8), 0);
            message[9] = 1; // paste immediately
            BinaryPrimitives.WriteInt32BigEndian(message.AsSpan(10, 4), utf8Text.Length);
            utf8Text.CopyTo(message.AsSpan(14));
        }
        else
        {
            message = new byte[5 + utf8Text.Length];
            message[0] = 1; // TYPE_INJECT_TEXT
            BinaryPrimitives.WriteInt32BigEndian(message.AsSpan(1, 4), utf8Text.Length);
            utf8Text.CopyTo(message.AsSpan(5));
        }

        await channel.WriteLock.WaitAsync(cancellationToken);
        try
        {
            await channel.Stream.WriteAsync(message, cancellationToken);
            await channel.Stream.FlushAsync(cancellationToken);
        }
        finally
        {
            channel.WriteLock.Release();
        }
    }

    private static Task RunTextAsync(string serial, string text, CancellationToken cancellationToken)
    {
        if (text.All(character => character <= 127))
        {
            return RunAdbAsync(serial, ["shell", "input", "text", EscapeInputText(text)], cancellationToken);
        }

        return Task.Run(() => ADBService.TypeUnicodeText(serial, text), cancellationToken);
    }

    private static async Task RunDoubleTapAsync(string serial, int x, int y, CancellationToken cancellationToken)
    {
        string[] arguments = ["shell", "input", "tap", x.ToString(), y.ToString()];
        await RunAdbAsync(serial, arguments, cancellationToken);
        await Task.Delay(80, cancellationToken);
        await RunAdbAsync(serial, arguments, cancellationToken);
    }

    private static string EscapeInputText(string value)
    {
        StringBuilder escaped = new();
        foreach (char character in value)
        {
            if (char.IsControl(character)) continue;
            if (character == ' ') { escaped.Append("%s"); continue; }
            if ("\\\"'&|;<>()$`*!?[]{}#~".Contains(character)) escaped.Append('\\');
            escaped.Append(character);
        }
        return escaped.ToString();
    }

    private static async Task ForwardAsync(NetworkStream source, WebSocket target, CancellationToken cancellationToken)
    {
        byte[] codecId = new byte[4];
        await ReadExactlyAsync(source, codecId, cancellationToken);
        if (!codecId.AsSpan().SequenceEqual("h264"u8)) throw new InvalidDataException("Stream không phải H.264.");

        byte[] header = new byte[12];
        while (target.State == WebSocketState.Open)
        {
            await ReadExactlyAsync(source, header, cancellationToken);
            ulong ptsFlags = BinaryPrimitives.ReadUInt64BigEndian(header);
            if ((ptsFlags & (1UL << 63)) != 0) { await SendSizeAsync(target, header, cancellationToken); continue; }
            int size = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(8));
            if (size <= 0 || size > 16 * 1024 * 1024) throw new InvalidDataException("Frame H.264 không hợp lệ.");
            byte[] packet = new byte[size + 9];
            packet[0] = (byte)(((ptsFlags & (1UL << 62)) != 0 ? 1 : 0) | ((ptsFlags & (1UL << 61)) != 0 ? 2 : 0));
            BinaryPrimitives.WriteInt64BigEndian(packet.AsSpan(1, 8), (long)(ptsFlags & ((1UL << 61) - 1)));
            await ReadExactlyAsync(source, packet.AsMemory(9), cancellationToken);
            await target.SendAsync(packet, WebSocketMessageType.Binary, true, cancellationToken);
        }
    }

    private static Process StartServer(string serial, string scid, int maxSize, int maxFps, StringBuilder log)
    {
        Process process = new() { StartInfo = new ProcessStartInfo { FileName = AdbPath, WorkingDirectory = Path.GetDirectoryName(AdbPath)!, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true } };
        int bitRate = Math.Clamp(maxSize * maxFps * 80, 1_000_000, 8_000_000);
        foreach (string arg in new[] { "-s", serial, "shell", "CLASSPATH=/data/local/tmp/h2phone-scrcpy-4.1.jar", "app_process", "/", "com.genymobile.scrcpy.Server", Version, $"scid={scid}", "tunnel_forward=true", "audio=false", "control=true", "cleanup=true", "send_device_meta=false", "send_dummy_byte=false", "send_stream_meta=true", $"max_size={maxSize}", $"max_fps={maxFps}", $"video_bit_rate={bitRate}", "log_level=warn" }) process.StartInfo.ArgumentList.Add(arg);
        process.ErrorDataReceived += (_, eventArgs) => { if (!string.IsNullOrWhiteSpace(eventArgs.Data)) lock (log) log.AppendLine(eventArgs.Data); };
        process.OutputDataReceived += (_, eventArgs) => { if (!string.IsNullOrWhiteSpace(eventArgs.Data)) lock (log) log.AppendLine(eventArgs.Data); };
        process.Start();
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        return process;
    }

    private static async Task RunAdbAsync(string serial, string[] args, CancellationToken cancellationToken)
    {
        using Process process = new() { StartInfo = new ProcessStartInfo { FileName = AdbPath, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true } };
        process.StartInfo.ArgumentList.Add("-s"); process.StartInfo.ArgumentList.Add(serial);
        foreach (string arg in args) process.StartInfo.ArgumentList.Add(arg);
        process.Start(); string error = await process.StandardError.ReadToEndAsync(cancellationToken); await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0) throw new InvalidOperationException(error.Trim());
    }

    private static async Task SendControlSizeAsync(string serial, WebSocket socket, CancellationToken cancellationToken)
    {
        using Process process = new() { StartInfo = new ProcessStartInfo { FileName = AdbPath, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true } };
        foreach (string arg in new[] { "-s", serial, "shell", "wm", "size" }) process.StartInfo.ArgumentList.Add(arg);
        process.Start();
        string output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        MatchCollection matches = Regex.Matches(output, @"(\d+)x(\d+)");
        if (matches.Count == 0) return;
        Match size = matches[^1]; // wm size may contain Physical and Override; the last value is the active one.
        int width = int.Parse(size.Groups[1].Value);
        int height = int.Parse(size.Groups[2].Value);
        byte[] json = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { type = "controlSize", width, height }));
        await socket.SendAsync(json, WebSocketMessageType.Text, true, cancellationToken);
    }

    private static async Task<TcpClient> ConnectAsync(int port, CancellationToken cancellationToken)
    {
        for (int i = 0; i < 50; i++) { TcpClient client = new() { NoDelay = true }; try { await client.ConnectAsync(IPAddress.Loopback, port, cancellationToken); return client; } catch { client.Dispose(); await Task.Delay(100, cancellationToken); } }
        throw new IOException("Không kết nối được scrcpy 4.1.");
    }

    private async Task ConnectAndForwardAsync(string serial, int port, WebSocket webSocket, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            using TcpClient videoClient = await ConnectAsync(port, cancellationToken);
            using TcpClient controlClient = await ConnectAsync(port, cancellationToken);
            ScrcpyControlChannel channel = new(controlClient.GetStream());
            _controlChannels[serial] = channel;
            try
            {
                await ForwardAsync(videoClient.GetStream(), webSocket, cancellationToken);
                return;
            }
            catch (EndOfStreamException error) when (attempt < 11 && webSocket.State == WebSocketState.Open)
            {
                lastError = error;
                await Task.Delay(250, cancellationToken);
            }
            finally
            {
                ((ICollection<KeyValuePair<string, ScrcpyControlChannel>>)_controlChannels)
                    .Remove(new KeyValuePair<string, ScrcpyControlChannel>(serial, channel));
            }
        }

        throw new IOException("scrcpy 4.1 chưa sẵn sàng sau nhiều lần handshake.", lastError);
    }

    private static async Task ReadExactlyAsync(Stream stream, Memory<byte> buffer, CancellationToken cancellationToken) { int offset = 0; while (offset < buffer.Length) { int read = await stream.ReadAsync(buffer[offset..], cancellationToken); if (read == 0) throw new EndOfStreamException("scrcpy 4.1 đã đóng stream."); offset += read; } }
    private static async Task SendSizeAsync(WebSocket socket, byte[] header, CancellationToken token) { int width = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(4)); int height = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(8)); await socket.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { type = "size", width, height })), WebSocketMessageType.Text, true, token); }
    private static int GetFreePort() { TcpListener listener = new(IPAddress.Loopback, 0); listener.Start(); int port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop(); return port; }
    private static string AdbPath => Path.Combine(AppContext.BaseDirectory, "Resources", "scrcpy", "adb.exe");
    private static string ServerPath => Path.Combine(AppContext.BaseDirectory, "Resources", "scrcpy", "scrcpy-server");

    private sealed record ScrcpyControlChannel(NetworkStream Stream)
    {
        public SemaphoreSlim WriteLock { get; } = new(1, 1);
    }
}
