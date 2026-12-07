using System.Text.Json.Serialization;

namespace H2.Server.Android.Models.RandomInfo
{
    public class CarrierAttribute
    {
        [JsonPropertyName("mcc")]
        public string Mcc { get; set; } = string.Empty;

        [JsonPropertyName("mnc")]
        public string Mnc { get; set; } = string.Empty;
    }
}
