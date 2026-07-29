
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Models.Devices
{
    public class ConfigurationModel
    {
  
        public bool IsTurnOffWifiBeforeChange { get; set; } = true;

    
        public bool IsTurnOnWifiWhenPhoneBooted { get; set; } = true;

     
        public int DeviceType { get; set; } = 1;

       
        public int RemoteDeviceWidth { get; set; } = 360;

        public int RemoteDeviceHeight { get; set; } = 640;

      
        public bool IsAutoCloseRemote { get; set; }

   
        public bool IsDisableChPlay { get; set; }

    
        public bool IsDeepCleanGoogleData { get; set; }

        public string CustomLatitude { get; set; } = string.Empty;


        public string CustomLongitude { get; set; } = string.Empty;

  
        public int ScreenLock { get; set; } = 1;

     
        public int ApiPort { get; set; } = 9999;

     
        public string ApkPath { get; set; } = string.Empty;


        public string ApkPath2 { get; set; } = string.Empty;

 
        public bool IsFakeDeviceMAC { get; set; } = true;

      
        public bool IsOffWifiWhenChangeSocks { get; set; } = true;

     
        public bool IsBackupFull { get; set; }
    }
}
