using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Requests.Devices;

namespace H2PHONE.Server.Requests.Devices
{
    public class ChangeDeviceRequest
    {
        public DeviceModel TempInfo { get; set; } = new DeviceModel();

        public RandomDeviceRequest Options { get; set; } = new RandomDeviceRequest();

        public bool ResetFactory { get; set; }
    }
}