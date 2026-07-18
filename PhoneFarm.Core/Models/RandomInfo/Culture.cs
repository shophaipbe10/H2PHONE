using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.RandomInfo
{
    public class Culture
    {
       
        public int Id { get; set; }

   
        public string CountryName { get; set; }

     
        public string CountryCode { get; set; }

        public string Language { get; set; }

    
        public string TimeZone { get; set; }

    
        public string CallingCode { get; set; }
    }
}
