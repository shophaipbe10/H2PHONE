using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using H2PHONE.Core.Services.Android;
using Titanium.Web.Proxy;
using Titanium.Web.Proxy.Models;

namespace H2PHONE.Core.Services.Proxy;

internal sealed class AuthenticatedProxyRelay : IDisposable
{
    private static readonly ConcurrentDictionary<string, AuthenticatedProxyRelay> Relays = new();
    private readonly ProxyServer _server;

    internal AuthenticatedProxyRelay(string host, int port, string user, string password)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        LocalPort = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        _server = new ProxyServer();
        var upstream = new ExternalProxy
        {
            HostName = host,
            Port = port,
            UserName = user,
            Password = password,
            UseDefaultCredentials = false,
            BypassLocalhost = false
        };
        _server.ForwardToUpstreamGateway = false;
        _server.UpStreamHttpProxy = upstream;
        _server.UpStreamHttpsProxy = upstream;
        _server.AddEndPoint(new ExplicitProxyEndPoint(IPAddress.Loopback, LocalPort, decryptSsl: false));
        try { _server.Start(changeSystemProxySettings: false); }
        catch { _server.Dispose(); throw; }
    }

    public int LocalPort { get; }

    public static async Task<string> AttachAsync(string deviceId, string host, int port, string user, string password, CancellationToken cancellationToken)
    {
        await DetachAsync(deviceId, cancellationToken);
        var relay = new AuthenticatedProxyRelay(host, port, user, password);
        try
        {
            await ADBCommandService.ExecuteAdbAsync(deviceId,
                ["reverse", $"tcp:{relay.LocalPort}", $"tcp:{relay.LocalPort}"], cancellationToken: cancellationToken);
            Relays[deviceId] = relay;
            return $"127.0.0.1:{relay.LocalPort}";
        }
        catch
        {
            relay.Dispose();
            throw;
        }
    }

    public static async Task DetachAsync(string deviceId, CancellationToken cancellationToken = default)
    {
        if (!Relays.TryRemove(deviceId, out var relay)) return;
        relay.Dispose();
        try
        {
            await ADBCommandService.ExecuteAdbAsync(deviceId,
                ["reverse", "--remove", $"tcp:{relay.LocalPort}"], cancellationToken: cancellationToken);
        }
        catch { /* The device may already be disconnected. */ }
    }

    public static bool IsAttachedEndpoint(string deviceId, string endpoint) =>
        Relays.TryGetValue(deviceId, out var relay) &&
        string.Equals(endpoint, $"127.0.0.1:{relay.LocalPort}", StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        _server.Stop();
        _server.Dispose();
    }
}
