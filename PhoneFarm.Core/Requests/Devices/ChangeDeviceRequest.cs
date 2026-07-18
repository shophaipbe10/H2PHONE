using PhoneFarm.Core.Models.Devices;
using PhoneFarm.Core.Requests.Devices;

namespace PhoneFarm.Server.Requests.Devices
{
    public class ChangeDeviceRequest
    {
        public DeviceModel TempInfo { get; set; } = new DeviceModel();

        public RandomDeviceRequest Options { get; set; } = new RandomDeviceRequest();

        public bool ResetFactory { get; set; }
    }
}