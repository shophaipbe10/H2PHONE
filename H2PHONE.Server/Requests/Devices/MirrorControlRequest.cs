namespace H2PHONE.Server.Requests.Devices;
public sealed class MirrorControlRequest { public string Action { get; set; } = ""; public int X { get; set; } public int Y { get; set; } public int X2 { get; set; } public int Y2 { get; set; } public int Duration { get; set; } = 250; public string KeyCode { get; set; } = ""; public string Text { get; set; } = ""; }
