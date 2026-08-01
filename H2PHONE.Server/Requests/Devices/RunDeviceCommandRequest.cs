namespace H2PHONE.Server.Requests.Devices
{
    public sealed class RunDeviceCommandRequest
    {
        public string Tool { get; set; } = "adb";
        public string Command { get; set; } = string.Empty;
    }
}
