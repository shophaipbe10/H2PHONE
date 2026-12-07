
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;
using H2.Server.Android.Models.RandomInfo;
using H2.Server.Android.Services.Files;

namespace H2.Server.Android.Services.RandomInfo
{
    public class LocationService
    {
        public static List<Location> GetLocations()
        {
            List<Location> locations = new List<Location>();
            AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly assembly) => assembly.GetName().Name?.Contains("POCO") == true);

            foreach (string locationLine in EmbeddedResourceService.ReadLines("location.txt"))
            {
                string[] parts = locationLine.Split('|');
                if (parts.Length < 6)
                {
                    continue;
                }

                locations.Add(new Location
                {
                    CountryCode = parts[1].Trim(),
                    Region = parts[3].Trim(),
                    Latitude = parts[4].Trim(),
                    Longitude = parts[5].Trim()
                });
            }

            return locations;
        }

        public static List<Location> GetCustomLocations()
        {
            List<Location> locations = new List<Location>();
            try
            {
                string path = AppStoragePathService.Default.GetUserProfilePath(
                    "MiChanger",
                    "config",
                    "locations.txt"
                );
                if (File.Exists(path))
                {
                    foreach (string locationLine in File.ReadLines(path))
                    {
                        string[] coordinates = locationLine.Split('|', ',');
                        if (coordinates.Length == 2)
                        {
                            locations.Add(new Location
                            {
                                Latitude = coordinates[0].Trim(),
                                Longitude = coordinates[1].Trim()
                            });
                        }
                    }
                }
            }
            catch
            {
            }
            return locations;
        }

        public static Location GetByCountry(string countryCode, List<Location> locationInfos)
        {
            List<Location> matchingLocations = (from x in locationInfos
                                                where x.CountryCode.ToLower().Equals(countryCode.ToLower())
                                                select x).ToList<Location>();
            bool hasLocations = matchingLocations != null && matchingLocations.Count > 0;
            Location result;
            if (hasLocations)
            {
                Location locationInfo = (from l in matchingLocations
                                         orderby Guid.NewGuid().ToString()
                                         select l).FirstOrDefault<Location>()!;
                LocationService.RandomAroundLocation(locationInfo);
                result = locationInfo;
            }
            else
            {
                Location locationInfo2 = (from l in locationInfos
                                          orderby Guid.NewGuid().ToString()
                                          select l).FirstOrDefault<Location>()!;
                LocationService.RandomAroundLocation(locationInfo2);
                result = locationInfo2;
            }
            return result;
        }

        private static void RandomAroundLocation(object location)
        {
            Random random = new Random();

            try
            {
                double lat = Convert.ToDouble(((Location)location).Latitude, CultureInfo.InvariantCulture);
                double lon = Convert.ToDouble(((Location)location).Longitude, CultureInfo.InvariantCulture);

                int latSign = random.Next(0, 100) > 50 ? 1 : -1;
                int lonSign = random.Next(0, 100) > 50 ? 1 : -1;

                double latOffset = latSign * random.NextDouble() / 30.0;
                double lonOffset = lonSign * random.NextDouble() / 30.0;

                lat += latOffset;
                lon += lonOffset;

                ((Location)location).Latitude = Math.Round(lat, 6).ToString(CultureInfo.InvariantCulture);
                ((Location)location).Longitude = Math.Round(lon, 6).ToString(CultureInfo.InvariantCulture);
            }
            catch
            {
            }
        }
    }
}
