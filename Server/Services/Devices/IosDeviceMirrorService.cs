using System.Buffers;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using H2.Server.Services.Ios;

namespace H2.Server.Services.Devices;

public sealed class IosDeviceMirrorService(IosControlService iosControl)
{
    private const int CapturePort = 29483;

    public async Task StreamAsync(string connectionId, WebSocket webSocket, int fps, CancellationToken cancellationToken)
    {
        string? forwardKey = null;
        try
        {
            JsonElement start = await iosControl.CallAsync(connectionId, "screen.start", new { port = CapturePort, fps }, cancellationToken);
            if (!start.TryGetProperty("capturing", out JsonElement capturing) || !capturing.GetBoolean())
                throw new InvalidOperationException("iPhone không khởi động được screen capture.");

            (string host, int port, forwardKey) = await iosControl.OpenDevicePortAsync(connectionId, CapturePort, cancellationToken);
            using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            await socket.ConnectAsync(host, port, cancellationToken);
            await ForwardStreamAsync(socket, webSocket, cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            if (webSocket.State == WebSocketState.Open)
            {
                byte[] message = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { type = "error", message = error.Message }));
                await webSocket.SendAsync(message, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        finally
        {
            try { await iosControl.CallAsync(connectionId, "screen.stop", new { }, CancellationToken.None); } catch { }
            iosControl.CloseDevicePort(forwardKey);
        }
    }

    private static async Task ForwardStreamAsync(Socket socket, WebSocket webSocket, CancellationToken cancellationToken)
    {
        byte[] header = new byte[4];
        byte[] buffer = ArrayPool<byte>.Shared.Rent(4 * 1024 * 1024);
        try
        {
            while (webSocket.State == WebSocketState.Open)
            {
                await ReceiveExactlyAsync(socket, header, cancellationToken);
                int size = checked((int)BinaryPrimitives.ReadUInt32BigEndian(header));
                if (size <= 0 || size > buffer.Length) throw new InvalidDataException($"Frame H.264 không hợp lệ: {size} byte.");
                await ReceiveExactlyAsync(socket, buffer.AsMemory(0, size), cancellationToken);
                await webSocket.SendAsync(buffer.AsMemory(0, size), WebSocketMessageType.Binary, true, cancellationToken);
            }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }

    private static async Task ReceiveExactlyAsync(Socket socket, Memory<byte> destination, CancellationToken cancellationToken)
    {
        int offset = 0;
        while (offset < destination.Length)
        {
            int read = await socket.ReceiveAsync(destination[offset..], SocketFlags.None, cancellationToken);
            if (read == 0) throw new EndOfStreamException("Kết nối screen capture đã đóng.");
            offset += read;
        }
    }
}
