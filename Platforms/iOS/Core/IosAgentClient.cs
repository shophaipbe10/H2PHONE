using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace H2.iOS.Core;

public sealed class IosAgentClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<JsonElement> CallAsync(
        string host,
        int port,
        string method,
        object? parameters = null,
        string? token = null,
        CancellationToken cancellationToken = default)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, cancellationToken);
        await using NetworkStream stream = client.GetStream();
        object request = new
        {
            jsonrpc = "2.0",
            id = Guid.NewGuid().ToString("N"),
            method,
            @params = parameters ?? new { },
            token = token ?? string.Empty
        };
        byte[] payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request, JsonOptions) + "\n");
        await stream.WriteAsync(payload, cancellationToken);

        using var response = new MemoryStream();
        var buffer = new byte[4096];
        while (response.Length <= IosProtocol.MaximumMessageBytes)
        {
            int read = await stream.ReadAsync(buffer, cancellationToken);
            if (read == 0) break;
            int newline = Array.IndexOf(buffer, (byte)'\n', 0, read);
            await response.WriteAsync(buffer.AsMemory(0, newline >= 0 ? newline : read), cancellationToken);
            if (newline >= 0) break;
        }
        if (response.Length == 0 || response.Length > IosProtocol.MaximumMessageBytes)
            throw new IOException("Agent iOS trả về dữ liệu rỗng hoặc vượt giới hạn.");

        using JsonDocument document = JsonDocument.Parse(response.ToArray());
        JsonElement root = document.RootElement;
        if (root.TryGetProperty("error", out JsonElement error))
        {
            string message = error.TryGetProperty("message", out JsonElement value)
                ? value.GetString() ?? "Agent iOS báo lỗi."
                : "Agent iOS báo lỗi.";
            throw new InvalidOperationException(message);
        }
        if (!root.TryGetProperty("result", out JsonElement result))
            throw new InvalidDataException("Phản hồi JSON-RPC không có result.");
        return result.Clone();
    }
}
