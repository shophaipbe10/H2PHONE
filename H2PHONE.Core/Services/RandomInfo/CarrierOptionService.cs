using System.Text.Json;
using H2PHONE.Core.Models.RandomInfo;
using H2PHONE.Core.Services.Files;

namespace H2PHONE.Core.Services.RandomInfo
{
    public static class CarrierOptionService
    {
        public static List<SimCarrier> GetCarriers()
        {
            string json = EmbeddedResourceService.ReadText("carriers.json");

            return JsonSerializer.Deserialize<List<SimCarrier>>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }
            )
                ?? new List<SimCarrier>();
        }

        public static List<CountryOptionResponse> GetCountries()
        {
            return GetCarriers()
                .Where(x => !string.IsNullOrEmpty(x.CountryName) && !string.IsNullOrEmpty(x.CountryIso))
                .GroupBy(x => x.CountryName)
                .Select(g =>
                {
                    SimCarrier item = g.First();

                    return new CountryOptionResponse
                    {
                        CountryName = item.CountryName,
                        CountryCode = item.CountryIso
                    };
                })
                .OrderBy(x => x.CountryName)
                .ToList();
        }

        public static List<CarrierOptionResponse> GetCarriersByCountry(string countryCode)
        {
            return GetCarriers()
                .Where(x =>
                    !string.IsNullOrEmpty(x.CountryIso) &&
                    x.CountryIso.Equals(countryCode, StringComparison.OrdinalIgnoreCase) &&
                    x.Attribute != null
                )
                .Select(x => new CarrierOptionResponse
                {
                    Name = x.Name,
                    Mcc = x.Attribute?.Mcc ?? string.Empty,
                    Mnc = x.Attribute?.Mnc ?? string.Empty,
                    CountryCode = x.CountryIso,
                    CountryName = x.CountryName
                })
                .OrderBy(x => x.Name)
                .ToList();
        }
    }

    public class CountryOptionResponse
    {
        public string CountryName { get; set; } = string.Empty;
        public string CountryCode { get; set; } = string.Empty;
    }

    public class CarrierOptionResponse
    {
        public string Name { get; set; } = string.Empty;
        public string Mcc { get; set; } = string.Empty;
        public string Mnc { get; set; } = string.Empty;
        public string CountryCode { get; set; } = string.Empty;
        public string CountryName { get; set; } = string.Empty;
    }
}
