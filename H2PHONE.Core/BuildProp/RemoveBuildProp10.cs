using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.BuildProp
{
    public class RemoveBuildProp10
    {
        public RemoveBuildProp10()
        {
            this.info = new List<string>();
            this.info.Add("ro.hardware.keystore");
            this.info.Add("ro.hardware.egl");
        }
        public List<string> info;
    }
}
