using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using H2.iOS.Core;

namespace H2.Server.Services.Ios;

public sealed class IosControlService(IosAgentClient client, IosUsbMuxService usbMux)
{
    private sealed record ActiveConnection(IosConnection Public, string Host, int Port);
    private readonly ConcurrentDictionary<string, ActiveConnection> connections = new(StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<IosUsbDevice>> ListUsbDevicesAsync(CancellationToken cancellationToken) =>
        usbMux.ListDevicesAsync(cancellationToken);

    public IReadOnlyList<IosConnection> ListConnections() => connections.Values.Select(value => value.Public).ToArray();

    public async Task<IosConnection> ConnectAsync(string transportValue, string? udid, string? address, int? requestedPort, string pairingCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pairingCode)) throw new ArgumentException("Nhập mã ghép đôi đang hiển thị trên iPhone.");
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
            JsonElement pair = await client.CallAsync(host, port, "pair", new { code = pairingCode.Trim() }, cancellationToken: cancellationToken);
            string token = pair.GetProperty("token").GetString() ?? throw new InvalidDataException("Agent không trả token.");
            string deviceName = pair.TryGetProperty("device", out JsonElement device) ? device.GetString() ?? "iPhone" : "iPhone";
            await client.CallAsync(host, port, "health", token: token, cancellationToken: cancellationToken);
            string id = Guid.NewGuid().ToString("N");
            var connection = new IosConnection(id, transport == IosTransport.Usb ? "usb" : "wifi", $"{host}:{port}", udid, token, deviceName);
            connections[id] = new ActiveConnection(connection, host, port);
            return connection;
        }
        catch
        {
            if (usb && !string.IsNullOrWhiteSpace(udid)) usbMux.StopForward(udid);
            throw;
        }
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
