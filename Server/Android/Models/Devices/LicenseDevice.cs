using H2.Server.Android.Enums;

namespace H2.Server.Android.Models.Devices
{
    public class LicenseDevice
    {
        public int DurationInDay { get; set; }
        public string SerialNo { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public long DateEnd { get; set; }
        public long DateStart { get; set; }
        public string Model { get; set; } = "HAIDEV";
    }

    public static class DeviceLicenseExtensions
    {
        public static bool IsActive(this DeviceModel device)
        {
            return device.Status != DeviceStatus.Offline &&
                   device.Licenses?.Exists(
                       license => !string.IsNullOrEmpty(license.Type)
                   ) == true;
        }

        public static bool HasLicense(this DeviceModel device)
        {
            return device.Licenses?.Exists(
                license => !string.IsNullOrEmpty(license.Type)
            ) == true;
        }
    }
}
