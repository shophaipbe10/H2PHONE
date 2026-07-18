using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.Devices
{
    public class LicensesModel
    {
      
        public List<License> Licenses { get; set; } = new List<License>();

        public string NextToken { get; set; } = string.Empty;

        public override string ToString()
        {
            return string.Join<License>("================\n", this.Licenses);
        }
    }
}
