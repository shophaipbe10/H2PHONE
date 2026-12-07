using System.Text.Json;
using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Services.Files;
using H2.Server.Android.Utils;
namespace H2.Server.Android.Services.RandomInfo
{
    public static class GpuService
    {
        private static List<ManufacturerGpu>? _manufacturerGpu;

        public static Gpu? RandomGpu(string? manufacturer) =>
            ListGpuInfo(manufacturer);

        public static Gpu? ListGpuInfo(string? manufacturer)
        {
            List<ManufacturerGpu> configs = GetManufacturerGpu();

            if (configs.Count == 0)
            {
                return null;
            }

            string key = StringUtils.NormalizeKey(manufacturer);

            ManufacturerGpu? config = configs.FirstOrDefault(x =>
                StringUtils.NormalizeKey(x.Manufacturer).Equals(key, StringComparison.OrdinalIgnoreCase)
            );

            if (config == null || config.GpuList == null || config.GpuList.Count == 0)
            {
                config = configs.FirstOrDefault(x =>
                    StringUtils.NormalizeKey(x.Manufacturer).Equals("generic", StringComparison.OrdinalIgnoreCase)
                );
            }

            if (config == null || config.GpuList == null || config.GpuList.Count == 0)
            {
                return null;
            }

            GpuRendererItem item = config.GpuList[Random.Shared.Next(config.GpuList.Count)];

            return new Gpu
            {
                GLVendor = item.Vendor,
                GLRenderer = item.Renderer
            };
        }

        private static List<ManufacturerGpu> GetManufacturerGpu()
        {
            if (_manufacturerGpu != null)
            {
                return _manufacturerGpu;
            }

            try
            {
                string json = EmbeddedResourceService.ReadAllText("gpu.json");

                _manufacturerGpu =
                    JsonSerializer.Deserialize<List<ManufacturerGpu>>(
                        json,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        }
                    )
                    ?? new List<ManufacturerGpu>();
            }
            catch
            {
                _manufacturerGpu = new List<ManufacturerGpu>();
            }

            return _manufacturerGpu;
        }


    }
}
