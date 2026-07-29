using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.BuildProp.V2
{
    public class RemoveBuildProp10V2
    {
        public RemoveBuildProp10V2()
        {
            this.info = new List<string>();
            this.info.Add("ro.hardware.keystore");
            this.info.Add("ro.hardware.egl");
        }

        public List<string> info;
    }
}
