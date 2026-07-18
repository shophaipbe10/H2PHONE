using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Services.Proxy
{
    public class ProxyResponseModel
    {
        // Token: 0x170000FB RID: 251
        // (get) Token: 0x06000464 RID: 1124 RVA: 0x00033D79 File Offset: 0x00031F79
        // (set) Token: 0x06000465 RID: 1125 RVA: 0x00033D81 File Offset: 0x00031F81
        [JsonProperty("ip")]
        public string IP { get; set; } = "";

        // Token: 0x170000FC RID: 252
        // (get) Token: 0x06000466 RID: 1126 RVA: 0x00033D8A File Offset: 0x00031F8A
        // (set) Token: 0x06000467 RID: 1127 RVA: 0x00033D92 File Offset: 0x00031F92
        [JsonProperty("query")]
        public string PublicIp { get; set; } = "";

        // Token: 0x170000FD RID: 253
        // (get) Token: 0x06000468 RID: 1128 RVA: 0x00033D9B File Offset: 0x00031F9B
        // (set) Token: 0x06000469 RID: 1129 RVA: 0x00033DA3 File Offset: 0x00031FA3
        [JsonProperty("regionName")]
        public string RegionName { get; set; }

        // Token: 0x170000FE RID: 254
        // (get) Token: 0x0600046A RID: 1130 RVA: 0x00033DAC File Offset: 0x00031FAC
        // (set) Token: 0x0600046B RID: 1131 RVA: 0x00033DB4 File Offset: 0x00031FB4
        [JsonProperty("country")]
        public string Country { get; set; }

        // Token: 0x170000FF RID: 255
        // (get) Token: 0x0600046C RID: 1132 RVA: 0x00033DBD File Offset: 0x00031FBD
        // (set) Token: 0x0600046D RID: 1133 RVA: 0x00033DC5 File Offset: 0x00031FC5
        [JsonProperty("org")]
        public string Org { get; set; }

        // Token: 0x17000100 RID: 256
        // (get) Token: 0x0600046E RID: 1134 RVA: 0x00033DCE File Offset: 0x00031FCE
        // (set) Token: 0x0600046F RID: 1135 RVA: 0x00033DD6 File Offset: 0x00031FD6
        [JsonProperty("city")]
        public string City { get; set; }

        // Token: 0x17000101 RID: 257
        // (get) Token: 0x06000470 RID: 1136 RVA: 0x00033DDF File Offset: 0x00031FDF
        // (set) Token: 0x06000471 RID: 1137 RVA: 0x00033DE7 File Offset: 0x00031FE7
        [JsonProperty("address")]
        public string Address { get; set; } = "";

        // Token: 0x17000102 RID: 258
        // (get) Token: 0x06000472 RID: 1138 RVA: 0x00033DF0 File Offset: 0x00031FF0
        // (set) Token: 0x06000473 RID: 1139 RVA: 0x00033DF8 File Offset: 0x00031FF8
        [JsonProperty("proto")]
        public string Proto { get; set; } = "ipv4";

        // Token: 0x17000103 RID: 259
        // (get) Token: 0x06000474 RID: 1140 RVA: 0x00033E01 File Offset: 0x00032001
        // (set) Token: 0x06000475 RID: 1141 RVA: 0x00033E09 File Offset: 0x00032009
        public string RawResponse { get; set; }
    }
}
