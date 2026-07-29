using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Models.RandomInfo
{
    public class Culture
    {
       
        public int Id { get; set; }

   
        public string CountryName { get; set; } = string.Empty;

     
        public string CountryCode { get; set; } = string.Empty;

        public string Language { get; set; } = string.Empty;

    
        public string TimeZone { get; set; } = string.Empty;

    
        public string CallingCode { get; set; } = string.Empty;
    }
}
