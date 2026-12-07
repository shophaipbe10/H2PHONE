using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Services.Files;
using System.Text.Json;

namespace H2.Server.Android.Services.RandomInfo
{
    public static class CultureService
    {

        private static List<Culture>? _cache;

        public static List<Culture> GetCultureInfos()
        {
            if (_cache != null)
            {
                return _cache;
            }

            var json = EmbeddedResourceService.ReadAllText("culture.json");

            if (string.IsNullOrWhiteSpace(json))
            {
                _cache = new List<Culture>();
                return _cache;
            }

            _cache = JsonSerializer.Deserialize<List<Culture>>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }
            ) ?? new List<Culture>();

            return _cache;
        }

        public static Culture? GetByCountryCode(string countryCode)
        {
            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return null;
            }

            return GetCultureInfos().FirstOrDefault(x =>
                string.Equals(
                    x.CountryCode,
                    countryCode.Trim(),
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }

        public static string GetCountryNameByCountryCode(string countryCode)
        {
            return GetByCountryCode(countryCode)?.CountryName ?? string.Empty;
        }

        public static string GetLanguageByCountryCode(string countryCode)
        {
            return GetByCountryCode(countryCode)?.Language ?? string.Empty;
        }

        public static string GetTimezoneByCountryCode(string countryCode)
        {
            return GetByCountryCode(countryCode)?.TimeZone ?? string.Empty;
        }

        public static string GetCallingCodeByCountryCode(string countryCode)
        {
            return GetByCountryCode(countryCode)?.CallingCode ?? string.Empty;
        }

        public static string GetAndroidLanguage(string countryCode)
        {
            var language = GetLanguageByCountryCode(countryCode);

            if (string.IsNullOrWhiteSpace(language))
            {
                return string.Empty;
            }

            return language.Split('-')[0].ToLower();
        }

        public static string GetAndroidCountry(string countryCode)
        {
            var language = GetLanguageByCountryCode(countryCode);

            if (string.IsNullOrWhiteSpace(language))
            {
                return string.Empty;
            }

            var parts = language.Split('-');

            if (parts.Length < 2)
            {
                return string.Empty;
            }

            return parts[1].ToUpper();
        }

        public static void ClearCache()
        {
            _cache = null;
        }
    }
}