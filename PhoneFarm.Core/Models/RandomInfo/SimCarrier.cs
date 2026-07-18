using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace PhoneFarm.Core.Models.RandomInfo
{
    public class SimCarrier
    {
     
        [JsonProperty("carrier_name")]
        public string Name { get; set; } = string.Empty;


        [JsonProperty("country_code")]
        public string CountryCode { get; set; } = string.Empty;

   
        [JsonProperty("country_name")]
        public string CountryName { get; set; } = string.Empty;

     
        [JsonProperty("country_iso")]
        public string CountryIso { get; set; } = string.Empty;

   
        [JsonProperty("carrier_attribute")]
        public CarrierAttribute? Attribute { get; set; }
    }
}
