using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using H2.Server.Android.BuildProp;

namespace H2.Server.Android.BuildProp
{
    public class RemoveBuildProp10
    {
        public List<string> info;
        public RemoveBuildProp10()
        {
            info = new List<string>();
            info.Add(BuildKeys.Common.HARDWARE_KEYSTORE);
            info.Add(BuildKeys.Common.HARDWARE_EGL);
        }

    }
}
