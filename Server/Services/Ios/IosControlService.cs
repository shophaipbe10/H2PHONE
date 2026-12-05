using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using H2.iOS.Core;

namespace H2.Server.Services.Ios;

public sealed class IosControlService(IosAgentClient client, IosUsbMuxService usbMux)
{
    private sealed record ActiveConnection(IosConnection Public, string Host, int Port, string DeviceId);
    private readonly ConcurrentDictionary<string, ActiveConnection> connections = new(StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<IosUsbDevice>> ListUsbDevicesAsync(CancellationToken cancellationToken) =>
        usbMux.ListDevicesAsync(cancellationToken);

    public IReadOnlyList<IosConnection> ListConnections() => connections.Values.Select(value => value.Public).ToArray();

    public async Task<IosConnection> ConnectAsync(string transportValue, string? udid, string? address, int? requestedPort, CancellationToken cancellationToken)
    {
        bool usb = string.Equals(transportValue, "usb", StringComparison.OrdinalIgnoreCase);
        string host;
        int port;
        IosTransport transport;
        if (usb)
        {
            if (string.IsNullOrWhiteSpace(udid)) throw new ArgumentException("Chọn UDID iPhone USB.");
            host = IPAddress.Loopback.ToString();
            port = await usbMux.StartForwardAsync(udid, IosProtocol.DefaultPort, cancellationToken);
            transport = IosTransport.Usb;
        }
        else
        {
            host = ValidateLanAddress(address);
            port = requestedPort is > 0 and <= 65535 ? requestedPort.Value : IosProtocol.DefaultPort;
            transport = IosTransport.Wifi;
        }

        try
        {
            JsonElement discovery = await client.CallAsync(host, port, "discover", cancellationToken: cancellationToken);
            string token = string.Empty;
            string deviceId = discovery.GetProperty("deviceId").GetString() ?? throw new InvalidDataException("Agent không trả deviceId.");
            string deviceName = discovery.TryGetProperty("device", out JsonElement device) ? device.GetString() ?? "iPhone" : "iPhone";
            await client.CallAsync(host, port, "health", cancellationToken: cancellationToken);
            string id = Guid.NewGuid().ToString("N");
            var connection = new IosConnection(id, transport == IosTransport.Usb ? "usb" : "wifi", $"{host}:{port}", udid, token, deviceName);
            connections[id] = new ActiveConnection(connection, host, port, deviceId);
            return connection;
        }
        catch
        {
            if (usb && !string.IsNullOrWhiteSpace(udid)) usbMux.StopForward(udid);
            throw;
        }
    }

    public async Task<IReadOnlyList<IosConnection>> ScanWifiAsync(CancellationToken cancellationToken)
    {
        var prefixes = NetworkInterface.GetAllNetworkInterfaces()
            .Where(item => item.OperationalStatus == OperationalStatus.Up)
            .SelectMany(item => item.GetIPProperties().UnicastAddresses)
            .Where(item => item.Address.AddressFamily == AddressFamily.InterNetwork)
            .Select(item => item.Address.GetAddressBytes())
            .Where(bytes => bytes[0] == 10 || (bytes[0] == 192 && bytes[1] == 168) || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31))
            .Select(bytes => $"{bytes[0]}.{bytes[1]}.{bytes[2]}")
            .Append("192.168.1")
            .Distinct()
            .ToArray();
        var found = new ConcurrentBag<IosConnection>();
        using var gate = new SemaphoreSlim(48);
        var tasks = prefixes.SelectMany(prefix => Enumerable.Range(1, 254).Select(async last =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                string host = $"{prefix}.{last}";
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(700);
                JsonElement discovery = await client.CallAsync(host, IosProtocol.DefaultPort, "discover", cancellationToken: timeout.Token);
                string? deviceId = discovery.GetProperty("deviceId").GetString();
                if (string.IsNullOrWhiteSpace(deviceId) || connections.Values.Any(value => value.Host == host)) return;
                await client.CallAsync(host, IosProtocol.DefaultPort, "health", cancellationToken: timeout.Token);
                string id = Guid.NewGuid().ToString("N");
                string name = discovery.TryGetProperty("device", out JsonElement value) ? value.GetString() ?? "iPhone" : "iPhone";
                var connection = new IosConnection(id, "wifi", $"{host}:{IosProtocol.DefaultPort}", null, string.Empty, name);
                connections[id] = new ActiveConnection(connection, host, IosProtocol.DefaultPort, deviceId!);
                found.Add(connection);
            }
            catch { }
            finally { gate.Release(); }
        })).ToArray();
        await Task.WhenAll(tasks);
        return found.ToArray();
    }

    public async Task<JsonElement> CallAsync(string connectionId, string method, JsonElement parameters, CancellationToken cancellationToken)
    {
        if (!connections.TryGetValue(connectionId, out ActiveConnection? connection)) throw new KeyNotFoundException("Kết nối iOS không tồn tại.");
        if (string.IsNullOrWhiteSpace(method)) throw new ArgumentException("Thiếu tên method JSON-RPC.");
        object rpcParams = parameters.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
            ? new { }
            : parameters;
        return await client.CallAsync(connection.Host, connection.Port, method.Trim(), rpcParams, connection.Public.Token, cancellationToken);
    }

    public async Task<JsonElement> CallAsync(string connectionId, string method, object? parameters, CancellationToken cancellationToken)
    {
        if (!connections.TryGetValue(connectionId, out ActiveConnection? connection)) throw new KeyNotFoundException("Kết nối iOS không tồn tại.");
        return await client.CallAsync(connection.Host, connection.Port, method, parameters, connection.Public.Token, cancellationToken);
    }

    public async Task<(string Host, int Port, string? ForwardKey)> OpenDevicePortAsync(string connectionId, int devicePort, CancellationToken cancellationToken)
    {
        if (!connections.TryGetValue(connectionId, out ActiveConnection? connection)) throw new KeyNotFoundException("Kết nối iOS không tồn tại.");
        if (connection.Public.Transport == "wifi") return (connection.Host, devicePort, null);
        string udid = connection.Public.Udid ?? throw new InvalidOperationException("Kết nối USB không có UDID.");
        string key = $"{udid}:{devicePort}:{connectionId}";
        int localPort = await usbMux.StartForwardAsync(udid, devicePort, cancellationToken, key);
        return (IPAddress.Loopback.ToString(), localPort, key);
    }

    public void CloseDevicePort(string? forwardKey)
    {
        if (!string.IsNullOrWhiteSpace(forwardKey)) usbMux.StopForward(forwardKey);
    }

    public bool Disconnect(string id)
    {
        if (!connections.TryRemove(id, out ActiveConnection? connection)) return false;
        if (connection.Public.Transport == "usb" && connection.Public.Udid is { Length: > 0 } udid) usbMux.StopDeviceForwards(udid);
        return true;
    }

    private static string ValidateLanAddress(string? value)
    {
        if (!IPAddress.TryParse(value?.Trim(), out IPAddress? address)) throw new ArgumentException("Địa chỉ Wi-Fi phải là IP LAN hợp lệ.");
        byte[] bytes = address.GetAddressBytes();
        bool allowed = IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal ||
            (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
             (bytes[0] == 10 || bytes[0] == 127 || (bytes[0] == 192 && bytes[1] == 168) || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)));
        if (!allowed) throw new ArgumentException("Chỉ cho phép IP mạng LAN của iPhone.");
        return address.ToString();
    }
}
