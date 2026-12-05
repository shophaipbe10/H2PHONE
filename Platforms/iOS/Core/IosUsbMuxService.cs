using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace H2.iOS.Core;

public sealed class IosUsbMuxService : IDisposable
{
    private readonly ConcurrentDictionary<string, Process> forwards = new(StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<IosUsbDevice>> ListDevicesAsync(CancellationToken cancellationToken = default)
    {
        string output = await RunAndCaptureAsync("idevice_id", "-l", cancellationToken);
        return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(udid => new IosUsbDevice(udid))
            .ToArray();
    }

    public async Task<int> StartForwardAsync(string udid, int devicePort, CancellationToken cancellationToken = default, string? forwardKey = null)
    {
        if (string.IsNullOrWhiteSpace(udid)) throw new ArgumentException("Thiếu UDID iPhone.", nameof(udid));
        string key = forwardKey ?? $"{udid}:{devicePort}";
        StopForward(key);
        int localPort = FindFreePort();
        var start = new ProcessStartInfo
        {
            FileName = "iproxy",
            Arguments = $"-u {udid} {localPort} {devicePort}",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        Process process;
        try { process = Process.Start(start) ?? throw new InvalidOperationException("Không khởi động được iproxy."); }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            throw new InvalidOperationException("Không tìm thấy iproxy. Hãy cài libimobiledevice và thêm vào PATH.", error);
        }
        forwards[key] = process;
        await Task.Delay(350, cancellationToken);
        if (process.HasExited)
        {
            string detail = await process.StandardError.ReadToEndAsync(cancellationToken);
            forwards.TryRemove(key, out _);
            process.Dispose();
            throw new InvalidOperationException($"iproxy dừng sớm: {detail}".Trim());
        }
        return localPort;
    }

    public void StopForward(string key)
    {
        if (!forwards.TryRemove(key, out Process? process)) return;
        try { if (!process.HasExited) process.Kill(true); } catch { }
        process.Dispose();
    }

    public void StopDeviceForwards(string udid)
    {
        foreach (string key in forwards.Keys.Where(key => key.StartsWith($"{udid}:", StringComparison.OrdinalIgnoreCase)))
            StopForward(key);
    }

    private static int FindFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static async Task<string> RunAndCaptureAsync(string fileName, string arguments, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo { FileName = fileName, Arguments = arguments, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        try
        {
            using Process process = Process.Start(start) ?? throw new InvalidOperationException($"Không khởi động được {fileName}.");
            string output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            string error = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0) throw new InvalidOperationException($"{fileName}: {error}".Trim());
            return output;
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            throw new InvalidOperationException($"Không tìm thấy {fileName}. Hãy cài libimobiledevice và thêm vào PATH.", error);
        }
    }

    public void Dispose()
    {
        foreach (string key in forwards.Keys) StopForward(key);
    }
}
