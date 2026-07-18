using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.BuildProp
{
    public class RemoveBuildProp10
    {
        // Token: 0x060004A8 RID: 1192 RVA: 0x000364DA File Offset: 0x000346DA
        public RemoveBuildProp10()
        {
            this.info = new List<string>();
            this.info.Add("ro.hardware.keystore");
            this.info.Add("ro.hardware.egl");
        }

        // Token: 0x04000380 RID: 896
        public List<string> info;
    }
}
