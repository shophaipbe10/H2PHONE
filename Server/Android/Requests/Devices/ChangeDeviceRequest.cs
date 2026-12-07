using H2.Server.Android.Models.Devices;
using H2.Server.Android.Requests.Devices;

namespace H2.Server.Android.Requests.Devices
{
    public class ChangeDeviceRequest
    {
        public DeviceModel TempInfo { get; set; } = new DeviceModel();

        public RandomDeviceRequest Options { get; set; } = new RandomDeviceRequest();

        public bool ResetFactory { get; set; }
    }
}
