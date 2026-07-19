using Newtonsoft.Json;

namespace H2PHONE.Core.Models.RandomInfo
{
    public class CarrierAttribute
    {
        [JsonProperty("mcc")]
        public string Mcc { get; set; } = string.Empty;

        [JsonProperty("mnc")]
        public string Mnc { get; set; } = string.Empty;
    }
}