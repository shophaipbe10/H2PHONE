using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Models.Devices
{
    public class DeviceConfigModel
    {

        [JsonPropertyName("serial")]
        public string Serial { get; set; } = string.Empty;


        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;


        [JsonPropertyName("wiped_packages")]
        public string[] Wipe_Packages { get; set; } = new string[0];


        [JsonPropertyName("uninstall_packages")]
        public string[] Uninstall_Packages { get; set; } = new string[0];


        [JsonPropertyName("backup_packages")]
        public string[] Backup_Packages { get; set; } = new string[0];


        [JsonPropertyName("is_fake_sim")]
        public bool IsFakeSim { get; set; } = true;


        [JsonPropertyName("is_uninstall")]
        public bool IsUnInstallOnChanger { get; set; }


        [JsonPropertyName("is_remove_gg_account")]
        public bool IsRemoveGGAccountOnChanger { get; set; }


        [JsonPropertyName("is_not_wipe_gg_account")]
        public bool IsNotWipeGGAccountOnChanger { get; set; }

        [JsonPropertyName("country_code")]
        public string CountryCode { get; set; } = string.Empty;


        [JsonPropertyName("country_name")]
        public string CountryName { get; set; } = string.Empty;


        [JsonPropertyName("carrier_name")]
        public string CarrierName { get; set; } = string.Empty;


        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;


        [JsonPropertyName("device_note")]
        public string NoteDevice { get; set; } = string.Empty;


        [JsonPropertyName("position_x")]
        public int PositionRemoteScreenX { get; set; }


        [JsonPropertyName("position_y")]
        public int PositionRemoteScreenY { get; set; }


        [JsonPropertyName("remember_wifi_name")]
        public string WifiName { get; set; } = string.Empty;


        [JsonPropertyName("is_remember_wifi_name")]
        public bool IsUseManualWifiName { get; set; }


        [JsonPropertyName("is_fake_mac_address")]
        public bool IsFakeDeviceMacAddress { get; set; }


        [JsonPropertyName("is_fake_wifi_mac_address")]
        public bool IsFakeWifiMacAddress { get; set; }


        [JsonPropertyName("fixed_sim_code")]
        public string FixedSimCode { get; set; } = string.Empty;


        [JsonPropertyName("select_pass_safetynet_device")]
        public bool SelectPassSafetyNetDevice { get; set; } = true;


        [JsonPropertyName("change_timezone")]
        public bool IsChangeTimeZone { get; set; } = true;


        [JsonPropertyName("fake_location")]
        public bool IsFakeLocation { get; set; } = true;

        [JsonPropertyName("setMediaVolumeAfterChange")]
        public bool SetMediaVolumeAfterChange { get; set; }

        [JsonPropertyName("random_carrier")]
        public bool IsRandomCarrier { get; set; }
    }
}
