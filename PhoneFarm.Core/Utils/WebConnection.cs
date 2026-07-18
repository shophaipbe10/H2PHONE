using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Utils
{
    internal class WebConnection : WebClient
    {
   
        internal int Timeout { get; set; }

        protected override WebRequest GetWebRequest(Uri Address)
        {
            WebRequest webRequest = base.GetWebRequest(Address);
            webRequest.Timeout = this.Timeout * 1000;
            return webRequest;
        }
    }
}
