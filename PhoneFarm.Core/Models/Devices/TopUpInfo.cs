using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.Devices
{
    public class TopUpInfo
    {
        public string Name { get; set; } = string.Empty;

        public string Package { get; set; } = string.Empty;
 
        public string Gmail { get; set; } = string.Empty;
 
        public string Password { get; set; } = string.Empty;

        public int TotalTopUp { get; set; }
        
        public bool IsDelay { get; set; }
     
        public int DelayTime { get; set; } 
        public bool StopRequired { get; set; }
    }
}
