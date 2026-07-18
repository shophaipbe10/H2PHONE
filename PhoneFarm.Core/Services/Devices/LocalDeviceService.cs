using Newtonsoft.Json;
using PhoneFarm.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.Devices
{
    public class LocalDeviceService
    {
        public static List<DeviceModel> GetAllDevice()
        {
            string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "devices\\device.json");
            List<DeviceModel> result = new List<DeviceModel>();
            bool flag = File.Exists(path);
            if (flag)
            {
                try
                {
                    result = JsonConvert.DeserializeObject<List<DeviceModel>>(File.ReadAllText(path));
                }
                catch
                {
                }
            }
            return result;
        }
    }
}
