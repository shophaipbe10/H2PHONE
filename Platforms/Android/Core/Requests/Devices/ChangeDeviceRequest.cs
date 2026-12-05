using H2.Android.Core.Models.Devices;
using H2.Android.Core.Requests.Devices;

namespace H2.Android.Core.Requests.Devices
{
    public class ChangeDeviceRequest
    {
        public DeviceModel TempInfo { get; set; } = new DeviceModel();

        public RandomDeviceRequest Options { get; set; } = new RandomDeviceRequest();

        public bool ResetFactory { get; set; }
    }
}
