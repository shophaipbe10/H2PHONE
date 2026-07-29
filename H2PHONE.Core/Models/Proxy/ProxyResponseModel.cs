using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Models.Proxy
{
    public class ProxyResponseModel
    {
      
        [JsonPropertyName("ip")]
        public string IP { get; set; } = "";
      
        [JsonPropertyName("query")]
        public string PublicIp { get; set; } = "";
      
        [JsonPropertyName("regionName")]
        public string RegionName { get; set; } = string.Empty;
       
        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;
      
        [JsonPropertyName("org")]
        public string Org { get; set; } = string.Empty;
     
        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;
    
        [JsonPropertyName("address")]
        public string Address { get; set; } = "";
        
        [JsonPropertyName("proto")]
        public string Proto { get; set; } = "ipv4";
     
        public string RawResponse { get; set; } = string.Empty;
    }
}
