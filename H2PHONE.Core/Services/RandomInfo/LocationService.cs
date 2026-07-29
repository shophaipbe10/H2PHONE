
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
            List<Location> list = new List<Location>();
            AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly assembly) => assembly.GetName().Name?.Contains("POCO") == true);
            string[] array = EmbeddedResourceService
             .ReadText("location.txt")
             .Split(new char[]
             {
                '\n'
             });
            foreach (string text in array)
            {
                list.Add(new Location
                {
                    CountryCode = text.Split(new char[]
                    {
                        '|'
                    })[1].Trim(),
                    Region = text.Split(new char[]
                    {
                        '|'
                    })[3].Trim(),
                    Latitude = text.Split(new char[]
                    {
                        '|'
                    })[4].Trim(),
                    Longitude = text.Split(new char[]
                    {
                        '|'
                    })[5].Trim()
                });
            }
            return list;
        }

        public static List<Location> GetCustomLocations()
        {
            List<Location> list = new List<Location>();
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "MiChanger", "config", "locations.txt");
                string text = string.Empty;
                                if (File.Exists(path))
                {
                    using (StreamReader streamReader = new StreamReader(path))
                    {
                        text = streamReader.ReadToEnd();
                    }
                    string[] array = text.Split(new char[]
                    {
                        '\n'
                    });
                    foreach (string text2 in array)
                    {
                        try
                        {
                            bool hasValidCoordinates = !string.IsNullOrEmpty(text2) && text2.Split(new char[]
                            {
                                '|',
                                ','
                            }).Length == 2;
                            if (hasValidCoordinates)
                            {
                                list.Add(new Location
                                {
                                    Latitude = text2.Split(new char[]
                                    {
                                        '|',
                                        ','
                                    })[0].Trim(),
                                    Longitude = text2.Split(new char[]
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
            return list;
        }

        public static Location GetByCountry(string countryCode, List<Location> locationInfos)
        {
            List<Location> list = (from x in locationInfos
                                       where x.CountryCode.ToLower().Equals(countryCode.ToLower())
                                       select x).ToList<Location>();
            bool hasLocations = list != null && list.Count > 0;
            Location result;
            if (hasLocations)
            {
                Location locationInfo = (from l in list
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
