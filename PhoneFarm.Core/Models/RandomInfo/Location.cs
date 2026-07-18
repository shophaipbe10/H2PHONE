using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.RandomInfo
{
    public class Location
    {
    
        public string CountryCode { get; set; } = string.Empty;
       
        public string Region { get; set; } = string.Empty;

        public string Latitude { get; set; } = string.Empty;

        public string Longitude { get; set; } = string.Empty;
    }
}
