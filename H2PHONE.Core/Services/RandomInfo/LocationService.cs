
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;
using H2PHONE.Core.Models.RandomInfo;
using H2PHONE.Core.Services.Files;

namespace H2PHONE.Core.Services.RandomInfo
{
    public class LocationService
    {
        public static List<Location> GetLocations()
        {
            List<Location> locations = new List<Location>();
            AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly assembly) => assembly.GetName().Name?.Contains("POCO") == true);
            string[] locationLines = EmbeddedResourceService
             .ReadText("location.txt")
             .Split(new char[]
             {
                '\n'
             });
            foreach (string locationLine in locationLines)
            {
                locations.Add(new Location
                {
                    CountryCode = locationLine.Split(new char[]
                    {
                        '|'
                    })[1].Trim(),
                    Region = locationLine.Split(new char[]
                    {
                        '|'
                    })[3].Trim(),
                    Latitude = locationLine.Split(new char[]
                    {
                        '|'
                    })[4].Trim(),
                    Longitude = locationLine.Split(new char[]
                    {
                        '|'
                    })[5].Trim()
                });
            }
            return locations;
        }

        public static List<Location> GetCustomLocations()
        {
            List<Location> locations = new List<Location>();
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "MiChanger", "config", "locations.txt");
                string fileContent = string.Empty;
                                if (File.Exists(path))
                {
                    using (StreamReader streamReader = new StreamReader(path))
                    {
                        fileContent = streamReader.ReadToEnd();
                    }
                    string[] locationLines = fileContent.Split(new char[]
                    {
                        '\n'
                    });
                    foreach (string locationLine in locationLines)
                    {
                        try
                        {
                            bool hasValidCoordinates = !string.IsNullOrEmpty(locationLine) && locationLine.Split(new char[]
                            {
                                '|',
                                ','
                            }).Length == 2;
                            if (hasValidCoordinates)
                            {
                                locations.Add(new Location
                                {
                                    Latitude = locationLine.Split(new char[]
                                    {
                                        '|',
                                        ','
                                    })[0].Trim(),
                                    Longitude = locationLine.Split(new char[]
                                    {
                                        '|',
                                        ','
                                    })[1].Trim()
                                });
                            }
                        }
                        catch
                        {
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
