using H2.Server.Android.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Resources;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Models.RandomInfo
{
    public class Gpu
    {
        public string GLVendor { get; set; } = string.Empty;

        public string GLRenderer { get; set; } = string.Empty;
    }

    public class ManufacturerGpu
    {
        public string Manufacturer { get; set; } = string.Empty;

        public List<GpuRendererItem> GpuList { get; set; } = new();
    }

    public class GpuRendererItem
    {
        public string Vendor { get; set; } = string.Empty;

        public string Renderer { get; set; } = string.Empty;
    }
}