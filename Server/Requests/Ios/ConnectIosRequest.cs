namespace H2.Server.Requests.Ios;

public sealed class ConnectIosRequest
{
    public string Transport { get; set; } = "usb";
    public string? Udid { get; set; }
    public string? Address { get; set; }
    public int? Port { get; set; }
    public string PairingCode { get; set; } = string.Empty;
}
