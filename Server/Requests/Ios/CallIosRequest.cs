using System.Text.Json;

namespace H2.Server.Requests.Ios;

public sealed class CallIosRequest
{
    public string Method { get; set; } = string.Empty;
    public JsonElement Params { get; set; }
}
