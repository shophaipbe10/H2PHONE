using System.Text.Json;
using H2.Android.Core.Models.RandomInfo;
using H2.Android.Core.Services.Files;
using H2.Android.Core.Utils;
namespace H2.Android.Core.Services.RandomInfo
{
    public static class GPUService
    {
        private static List<ManufacturerGpu>? _manufacturerGpu;

        public static GPU? RandomGpu(string? manufacturer) =>
            ListGPUInfo(manufacturer);

        public static GPU? ListGPUInfo(string? manufacturer)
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

            return new GPU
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
