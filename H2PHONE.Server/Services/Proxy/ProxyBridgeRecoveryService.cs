using System.Net;
using System.Net.Sockets;
using H2PHONE.Core.Services.Android;
using H2PHONE.Core.Services.Proxy;

namespace H2PHONE.Server.Services.Proxy;

public sealed class ProxyBridgeRecoveryService
{
    private readonly ILogger<ProxyBridgeRecoveryService> _logger;

    public ProxyBridgeRecoveryService(ILogger<ProxyBridgeRecoveryService> logger) => _logger = logger;

    public async Task CheckDeviceAsync(string deviceId, CancellationToken cancellationToken)
    {
        try
        {
            string endpoint = (await ADBCommandService.ExecuteAdbAsync(deviceId,
                ["shell", "settings", "get", "global", "http_proxy"],
                timeoutMilliseconds: 5000, cancellationToken: cancellationToken)).Trim();
            if (!TryGetLocalPort(endpoint, out int port)) return;

            if (AuthenticatedProxyRelay.IsAttachedEndpoint(deviceId, endpoint))
            {
                if (await AuthenticatedProxyRelay.EnsureReverseAsync(deviceId, endpoint, cancellationToken))
                    _logger.LogWarning("Restored ADB reverse for device {DeviceId}, proxy {Endpoint}", deviceId, endpoint);
            }
            else if (!AuthenticatedProxyRelay.HasActiveRelay(deviceId) &&
                     !await HasLocalListenerAsync(port, cancellationToken))
            {
                await ADBCommandService.ExecuteAdbAsync(deviceId,
                    ["shell", "settings", "put", "global", "http_proxy", ":0"],
                    timeoutMilliseconds: 5000, cancellationToken: cancellationToken);
                _logger.LogWarning("Cleared stale localhost proxy on device {DeviceId}: {Endpoint}", deviceId, endpoint);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not inspect proxy on device {DeviceId}", deviceId);
        }
    }

    private static bool TryGetLocalPort(string endpoint, out int port)
    {
        const string prefix = "127.0.0.1:";
        port = 0;
        return endpoint.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(endpoint[prefix.Length..], out port) && port is > 0 and <= 65535;
    }

    private static async Task<bool> HasLocalListenerAsync(int port, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        try
        {
            await client.ConnectAsync(IPAddress.Loopback, port, cancellationToken).AsTask()
                .WaitAsync(TimeSpan.FromMilliseconds(500), cancellationToken);
            return true;
        }
        catch (SocketException) { return false; }
        catch (TimeoutException) { return false; }
    }
}
