using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using H2.Android.Core.Services.Android;

namespace H2.Android.Core.Services.Proxy;

public sealed class AuthenticatedProxyRelay : IDisposable
{
    private static readonly ConcurrentDictionary<string, AuthenticatedProxyRelay> Relays = new();
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> DeviceLocks =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, BandwidthLimiter> BandwidthGroups = new();
    private readonly TcpListener _listener;
    private readonly ConcurrentDictionary<TcpClient, byte> _connections = new();
    private readonly CancellationTokenSource _stopping = new();
    private UpstreamSettings _upstream;
    private BandwidthLimiter? _bandwidthLimiter;
    private string _bandwidthGroup = string.Empty;
    private int _disposed;

    internal AuthenticatedProxyRelay(string host, int port, string user, string password, int localPort = 0)
    {
        _upstream = CreateSettings(host, port, user, password);
        _listener = new TcpListener(IPAddress.Loopback, localPort);
        _listener.Start();
        LocalPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _ = AcceptConnectionsAsync(_stopping.Token);
    }

    public int LocalPort { get; }

    private static UpstreamSettings CreateSettings(string host, int port, string user, string password) =>
        new(host, port, "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));

    internal void UpdateUpstream(string host, int port, string user, string password)
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(AuthenticatedProxyRelay));
        UpstreamSettings settings = CreateSettings(host, port, user, password);
        if (Volatile.Read(ref _upstream) == settings) return;
        Volatile.Write(ref _upstream, settings);
        foreach (TcpClient connection in _connections.Keys) connection.Dispose();
    }

    private void SetBandwidthLimit(string deviceId, int limitMbps, string group)
    {
        string key = string.IsNullOrWhiteSpace(group) ? deviceId : group;
        _bandwidthGroup = key;
        if (limitMbps <= 0)
        {
            Volatile.Write(ref _bandwidthLimiter, null);
            return;
        }
        BandwidthLimiter limiter = BandwidthGroups.GetOrAdd(key, _ => new BandwidthLimiter());
        limiter.SetRate(limitMbps);
        Volatile.Write(ref _bandwidthLimiter, limiter);
    }

    public static void UpdateBandwidthGroup(string group, int limitMbps)
    {
        if (string.IsNullOrWhiteSpace(group)) return;
        foreach (var relay in Relays.Values.Where(item => item._bandwidthGroup == group))
            relay.SetBandwidthLimit(group, limitMbps, group);
    }

    public static async Task<string> AttachAsync(string deviceId, string host, int port,
        string user, string password, CancellationToken cancellationToken, int configuredLocalPort = 0,
        int bandwidthLimitMbps = 0, string bandwidthGroup = "")
    {
        SemaphoreSlim deviceLock = DeviceLocks.GetOrAdd(deviceId, _ => new SemaphoreSlim(1, 1));
        await deviceLock.WaitAsync(cancellationToken);
        try
        {
            if (configuredLocalPort > 0 && Relays.TryGetValue(deviceId, out var existing) &&
                existing.LocalPort == configuredLocalPort)
            {
                string endpoint = $"127.0.0.1:{configuredLocalPort}";
                await EnsureReverseAsync(deviceId, endpoint, cancellationToken);
                existing.SetBandwidthLimit(deviceId, bandwidthLimitMbps, bandwidthGroup);
                existing.UpdateUpstream(host, port, user, password);
                return endpoint;
            }

            await DetachCoreAsync(deviceId, cancellationToken);
            AuthenticatedProxyRelay relay;
            try { relay = new AuthenticatedProxyRelay(host, port, user, password, configuredLocalPort); }
            catch (SocketException error) when (configuredLocalPort > 0)
            {
                throw new InvalidOperationException(
                    $"Cổng proxy {configuredLocalPort} của thiết bị {deviceId} đang bị sử dụng", error);
            }
            try
            {
                relay.SetBandwidthLimit(deviceId, bandwidthLimitMbps, bandwidthGroup);
                await ADBCommandService.ExecuteAdbAsync(deviceId,
                    ["reverse", $"tcp:{relay.LocalPort}", $"tcp:{relay.LocalPort}"],
                    cancellationToken: cancellationToken);
                Relays[deviceId] = relay;
                return $"127.0.0.1:{relay.LocalPort}";
            }
            catch
            {
                relay.Dispose();
                throw;
            }
        }
        finally { deviceLock.Release(); }
    }

    public static async Task DetachAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        SemaphoreSlim deviceLock = DeviceLocks.GetOrAdd(deviceId, _ => new SemaphoreSlim(1, 1));
        await deviceLock.WaitAsync(cancellationToken);
        try { await DetachCoreAsync(deviceId, cancellationToken); }
        finally { deviceLock.Release(); }
    }

    public static async Task<bool> DetachIfPortAsync(string deviceId, int localPort,
        CancellationToken cancellationToken = default)
    {
        SemaphoreSlim deviceLock = DeviceLocks.GetOrAdd(deviceId, _ => new SemaphoreSlim(1, 1));
        await deviceLock.WaitAsync(cancellationToken);
        try
        {
            if (!Relays.TryGetValue(deviceId, out var relay) || relay.LocalPort != localPort)
                return false;
            await DetachCoreAsync(deviceId, cancellationToken);
            return true;
        }
        finally { deviceLock.Release(); }
    }

    private static Task DetachCoreAsync(string deviceId, CancellationToken cancellationToken)
    {
        if (!Relays.TryRemove(deviceId, out var relay)) return Task.CompletedTask;
        relay.Dispose();
        return Task.CompletedTask;
    }

    public static bool IsAttachedEndpoint(string deviceId, string endpoint) =>
        Relays.TryGetValue(deviceId, out var relay) &&
        string.Equals(endpoint, $"127.0.0.1:{relay.LocalPort}", StringComparison.OrdinalIgnoreCase);

    public static bool HasActiveRelay(string deviceId) => Relays.ContainsKey(deviceId);

    public static async Task CloseAllAsync()
    {
        var cleanup = new List<Task>();
        foreach (var entry in Relays)
        {
            if (Relays.TryRemove(entry.Key, out var relay))
            {
                relay.Dispose();
                cleanup.Add(RemoveReverseOnShutdownAsync(entry.Key, relay.LocalPort));
            }
        }
        await Task.WhenAll(cleanup);
    }

    private static async Task RemoveReverseOnShutdownAsync(string deviceId, int port)
    {
        try
        {
            await ADBCommandService.ExecuteAdbAsync(deviceId,
                ["reverse", "--remove", $"tcp:{port}"], timeoutMilliseconds: 3000);
        }
        catch (Exception) { /* Device or ADB may already be disconnected. */ }
    }

    public static async Task<bool> EnsureReverseAsync(string deviceId, string endpoint,
        CancellationToken cancellationToken)
    {
        if (!IsAttachedEndpoint(deviceId, endpoint) || !Relays.TryGetValue(deviceId, out var relay))
            return false;

        string mapping = $"tcp:{relay.LocalPort} tcp:{relay.LocalPort}";
        string currentMappings = await ADBCommandService.ExecuteAdbAsync(deviceId,
            ["reverse", "--list"], timeoutMilliseconds: 5000, cancellationToken: cancellationToken);
        if (currentMappings.Contains(mapping, StringComparison.Ordinal)) return false;

        await ADBCommandService.ExecuteAdbAsync(deviceId,
            ["reverse", $"tcp:{relay.LocalPort}", $"tcp:{relay.LocalPort}"],
            timeoutMilliseconds: 5000, cancellationToken: cancellationToken);
        return true;
    }

    private async Task AcceptConnectionsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(cancellationToken); }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) when (cancellationToken.IsCancellationRequested) { break; }

            client.NoDelay = true;
            _connections.TryAdd(client, 0);
            _ = HandleClientAsync(client, cancellationToken);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            TcpClient? upstream = null;
            try
            {
                NetworkStream downstreamStream = client.GetStream();
                HeaderBlock? request;
                using (var headerTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    headerTimeout.CancelAfter(TimeSpan.FromSeconds(10));
                    request = await ReadHeaderAsync(downstreamStream, headerTimeout.Token);
                }
                if (request is null) return;

                bool tunnel = Encoding.Latin1.GetString(request.Value.Header)
                    .StartsWith("CONNECT ", StringComparison.OrdinalIgnoreCase);
                UpstreamSettings upstreamSettings = Volatile.Read(ref _upstream);
                upstream = new TcpClient { NoDelay = true };
                _connections.TryAdd(upstream, 0);
                using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    connectTimeout.CancelAfter(TimeSpan.FromSeconds(10));
                    await upstream.ConnectAsync(upstreamSettings.Host, upstreamSettings.Port, connectTimeout.Token);
                }

                NetworkStream upstreamStream = upstream.GetStream();
                byte[] authenticatedHeader = AddProxyAuthorization(request.Value.Header, upstreamSettings.Authorization, tunnel);
                await upstreamStream.WriteAsync(authenticatedHeader, cancellationToken);
                if (request.Value.Remainder.Length > 0)
                    await upstreamStream.WriteAsync(request.Value.Remainder, cancellationToken);

                if (tunnel)
                {
                    HeaderBlock? response;
                    using (var responseTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                    {
                        responseTimeout.CancelAfter(TimeSpan.FromSeconds(20));
                        response = await ReadHeaderAsync(upstreamStream, responseTimeout.Token);
                    }
                    if (response is null) return;
                    await downstreamStream.WriteAsync(response.Value.Header, cancellationToken);
                    if (response.Value.Remainder.Length > 0)
                        await downstreamStream.WriteAsync(response.Value.Remainder, cancellationToken);
                    if (!Encoding.Latin1.GetString(response.Value.Header)
                        .StartsWith("HTTP/1.1 200", StringComparison.OrdinalIgnoreCase) &&
                        !Encoding.Latin1.GetString(response.Value.Header)
                            .StartsWith("HTTP/1.0 200", StringComparison.OrdinalIgnoreCase))
                        return;
                }

                await PipeBothWaysAsync(client, upstream, cancellationToken);
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            finally
            {
                if (upstream != null)
                {
                    _connections.TryRemove(upstream, out _);
                    upstream.Dispose();
                }
                _connections.TryRemove(client, out _);
            }
        }
    }

    private async Task PipeBothWaysAsync(TcpClient client, TcpClient upstream,
        CancellationToken cancellationToken)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task toUpstream = CopyAsync(client.GetStream(), upstream.GetStream(), stop.Token);
        Task toClient = CopyAsync(upstream.GetStream(), client.GetStream(), stop.Token);
        Task first = await Task.WhenAny(toUpstream, toClient);
        if (first == toUpstream && toUpstream.IsCompletedSuccessfully)
        {
            try { upstream.Client.Shutdown(SocketShutdown.Send); }
            catch (SocketException) { }
            try { await toClient.WaitAsync(TimeSpan.FromSeconds(10), stop.Token); }
            catch (TimeoutException) { }
            catch (IOException) { }
        }
        stop.Cancel();
        try { await Task.WhenAll(toUpstream, toClient); }
        catch (OperationCanceledException) { }
        catch (IOException) { }
        catch (SocketException) { }
    }

    private async Task CopyAsync(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[16 * 1024];
        while (true)
        {
            int count = await source.ReadAsync(buffer, cancellationToken);
            if (count == 0) return;
            BandwidthLimiter? limiter = Volatile.Read(ref _bandwidthLimiter);
            if (limiter != null) await limiter.WaitAsync(count, cancellationToken);
            await destination.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
        }
    }

    private sealed class BandwidthLimiter
    {
        private readonly object _sync = new();
        private long _nextTick;
        private long _bytesPerSecond;

        public void SetRate(int megabitsPerSecond)
        {
            lock (_sync)
            {
                long rate = (long)megabitsPerSecond * 1_000_000 / 8;
                if (_bytesPerSecond == rate) return;
                _bytesPerSecond = rate;
                _nextTick = Stopwatch.GetTimestamp();
            }
        }

        public async Task WaitAsync(int bytes, CancellationToken cancellationToken)
        {
            long delayTicks;
            lock (_sync)
            {
                long now = Stopwatch.GetTimestamp();
                long start = Math.Max(now, _nextTick);
                delayTicks = start - now;
                _nextTick = start + (long)Math.Ceiling((double)bytes * Stopwatch.Frequency / _bytesPerSecond);
            }
            if (delayTicks > 0)
                await Task.Delay(TimeSpan.FromSeconds((double)delayTicks / Stopwatch.Frequency), cancellationToken);
        }
    }

    private static byte[] AddProxyAuthorization(byte[] header, string authorization, bool tunnel)
    {
        string[] lines = Encoding.Latin1.GetString(header).Split("\r\n", StringSplitOptions.None);
        var result = new StringBuilder(lines[0]);
        for (int index = 1; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.Length == 0) break;
            if (line.StartsWith("Proxy-Authorization:", StringComparison.OrdinalIgnoreCase)) continue;
            if (!tunnel && (line.StartsWith("Connection:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("Proxy-Connection:", StringComparison.OrdinalIgnoreCase))) continue;
            result.Append("\r\n").Append(line);
        }
        result.Append("\r\nProxy-Authorization: ").Append(authorization);
        if (!tunnel) result.Append("\r\nConnection: close\r\nProxy-Connection: close");
        result.Append("\r\n\r\n");
        return Encoding.Latin1.GetBytes(result.ToString());
    }

    private static async Task<HeaderBlock?> ReadHeaderAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var collected = new MemoryStream();
        byte[] buffer = new byte[4096];
        while (collected.Length < 65536)
        {
            int read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0) return null;
            collected.Write(buffer, 0, read);
            byte[] data = collected.GetBuffer();
            int length = (int)collected.Length;
            for (int index = Math.Max(0, length - read - 3); index <= length - 4; index++)
            {
                if (data[index] != '\r' || data[index + 1] != '\n' ||
                    data[index + 2] != '\r' || data[index + 3] != '\n') continue;
                int headerLength = index + 4;
                return new HeaderBlock(data[..headerLength], data[headerLength..length]);
            }
        }
        throw new IOException("Proxy request header exceeds 64 KiB");
    }

    private readonly record struct HeaderBlock(byte[] Header, byte[] Remainder);
    private sealed record UpstreamSettings(string Host, int Port, string Authorization);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _stopping.Cancel();
        _listener.Stop();
        foreach (TcpClient connection in _connections.Keys) connection.Dispose();
    }
}
