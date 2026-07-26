using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace H2PHONE.Core.Models.RandomInfo
{
    public class SimCarrier
    {
     
        [JsonPropertyName("carrier_name")]
        public string Name { get; set; } = string.Empty;


        [JsonPropertyName("country_code")]
        public string CountryCode { get; set; } = string.Empty;

   
        [JsonPropertyName("country_name")]
        public string CountryName { get; set; } = string.Empty;

     
        [JsonPropertyName("country_iso")]
        public string CountryIso { get; set; } = string.Empty;

   
        [JsonPropertyName("carrier_attribute")]
        public CarrierAttribute? Attribute { get; set; }
    }
}
