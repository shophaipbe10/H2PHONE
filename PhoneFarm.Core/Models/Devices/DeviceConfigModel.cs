using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Models.Devices
{
    public class DeviceConfigModel
    {

        [JsonProperty("serial")]
        public string Serial { get; set; } = string.Empty;

       
        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

      
        [JsonProperty("wiped_packages")]
        public string[] Wipe_Packages { get; set; } = new string[0];

       
        [JsonProperty("uninstall_packages")]
        public string[] Uninstall_Packages { get; set; } = new string[0];

      
        [JsonProperty("backup_packages")]
        public string[] Backup_Packages { get; set; } = new string[0];

      
        [JsonProperty("is_fake_sim")]
        public bool IsFakeSim { get; set; } = true;

       
        [JsonProperty("is_uninstall")]
        public bool IsUnInstallOnChanger { get; set; }

       
        [JsonProperty("is_remove_gg_account")]
        public bool IsRemoveGGAccountOnChanger { get; set; }

  
        [JsonProperty("is_not_wipe_gg_account")]
        public bool IsNotWipeGGAccountOnChanger { get; set; }

        [JsonProperty("country_code")]
        public string CountryCode { get; set; } = string.Empty;

    
        [JsonProperty("country_name")]
        public string CountryName { get; set; } = string.Empty;


        [JsonProperty("carrier_name")]
        public string CarrierName { get; set; } = string.Empty;

    
        [JsonProperty("url")]
        public string Url { get; set; } = string.Empty;

 
        [JsonProperty("device_note")]
        public string NoteDevice { get; set; } = string.Empty;

  
        [JsonProperty("position_x")]
        public int PositionRemoteScreenX { get; set; }

        
        [JsonProperty("position_y")]
        public int PositionRemoteScreenY { get; set; }

      
        [JsonProperty("remember_wifi_name")]
        public string WifiName { get; set; } = string.Empty;

    
        [JsonProperty("is_remember_wifi_name")]
        public bool IsUseManualWifiName { get; set; }


        [JsonProperty("is_fake_mac_address")]
        public bool IsFakeDeviceMacAddress { get; set; }


        [JsonProperty("is_fake_wifi_mac_address")]
        public bool IsFakeWifiMacAddress { get; set; }


        [JsonProperty("fixed_sim_code")]
        public string FixedSimCode { get; set; } = string.Empty;

  
        [JsonProperty("select_pass_safetynet_device")]
        public bool SelectPassSafetyNetDevice { get; set; } = true;


        [JsonProperty("change_timezone")]
        public bool IsChangeTimeZone { get; set; } = true;

    
        [JsonProperty("fake_location")]
        public bool IsFakeLocation { get; set; } = true;

        [JsonProperty("random_carrier")]
        public bool IsRandomCarrier { get; set; }
    }
}
