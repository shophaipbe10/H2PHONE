using System.Text.Json;
using H2PHONE.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Services.Devices
{
    public class LocalDeviceService
    {
        public static List<DeviceModel> GetAllDevice()
        {
            string baseDirectory = Path.GetDirectoryName(
                Assembly.GetExecutingAssembly().Location
            ) ?? AppContext.BaseDirectory;
            string path = Path.Combine(baseDirectory, "devices\\device.json");
            List<DeviceModel> result = new List<DeviceModel>();
            bool flag = File.Exists(path);
            if (flag)
            {
                try
                {
                    result = JsonSerializer.Deserialize<List<DeviceModel>>(
                        File.ReadAllText(path),
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        }
                    ) ?? new List<DeviceModel>();
                }
                catch
                {
                }
            }
            return result;
        }
    }
}
