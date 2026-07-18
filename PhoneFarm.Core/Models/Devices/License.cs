using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.Devices
{
    public class License
    {

        public int DurationInDay { get; set; }

        public string SerialNo { get; set; }
        public string Type { get; set; }
        public string Email { get; set; }

        public long DateEnd { get; set; }

        public long DateStart { get; set; }

        public string Model { get; set; } = "HAIDEV";

        public override string ToString()
        {
            return string.Format("Duration In Day: {0} \nSerialNo: {1} \nType: {2} \nEmail: {3}", new object[]
            {
                this.DurationInDay,
                this.SerialNo,
                this.Type,
                this.Email
            });
        }
    }
}
