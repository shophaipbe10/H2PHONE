using System.Text.Json;
using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Requests.Devices;
using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Services.RandomInfo
{
    public static class CarrierOptionService
    {
        public static List<SimCarrier> GetCarriers()
        {
            string json = EmbeddedResourceService.ReadAllText("carriers.json");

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

        public static SimCarrier? FindCarrier(RandomDeviceRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            List<SimCarrier> carriers = GetCarriers()
                .Where(carrier => carrier.Attribute != null)
                .ToList();

            if (carriers.Count == 0)
            {
                return null;
            }

            List<SimCarrier> candidates = string.IsNullOrWhiteSpace(request.CountryCode)
                ? carriers
                : carriers.Where(carrier => carrier.CountryIso.Equals(
                    request.CountryCode,
                    StringComparison.OrdinalIgnoreCase
                )).ToList();

            if (candidates.Count == 0)
            {
                candidates = carriers;
            }

            if (request.IsRandomCarrier)
            {
                return candidates[Random.Shared.Next(candidates.Count)];
            }

            return candidates.FirstOrDefault(carrier =>
                (
                    string.IsNullOrEmpty(request.CarrierName) ||
                    carrier.Name.Equals(request.CarrierName, StringComparison.OrdinalIgnoreCase)
                ) &&
                (
                    string.IsNullOrEmpty(request.CarrierMnc) ||
                    carrier.Attribute!.Mnc.Equals(request.CarrierMnc, StringComparison.OrdinalIgnoreCase)
                )
            ) ?? candidates[0];
        }
    }

}
