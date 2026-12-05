using System.Text.Json.Serialization;

namespace H2.iOS.Core;

public static class IosProtocol
{
    public const int Version = 1;
    public const int DefaultPort = 29482;
    public const int MaximumMessageBytes = 1024 * 1024;
}

public enum IosTransport
{
    Usb,
    Wifi
}

public sealed record IosUsbDevice(string Udid);

public sealed record IosConnectionRequest(
    IosTransport Transport,
    string? Udid,
    string? Address,
    int? Port,
    string PairingCode);

public sealed record IosConnection(
    string Id,
    string Transport,
    string Endpoint,
    string? Udid,
    [property: JsonIgnore] string Token,
    string DeviceName);

public sealed record IosRpcRequest(string ConnectionId, string Method, object? Params);
