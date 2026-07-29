
using System.Text.Json.Serialization;
using H2PHONE.Core.Enums;
using H2PHONE.Core.Models.RandomInfo;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.Models.Devices
{
    public class DeviceModel : ICloneable
    {
     
        public bool IsCloseRequired { get; set; }

   
        public string BackupNote { get; set; } = string.Empty;

   
        public bool HasSimCardInserted { get; set; }

    
        public DeviceStatus Status { get; set; }

    
        public DeviceActionStatus ActionStatus { get; set; }

     
        public string DeviceId { get; set; } = string.Empty;


        public bool IsChecked { get; set; } = true;

        public PhoneType PhoneType { get; set; }


        public int OriginOS { get; set; }

    
        public string PassSafetyNetStr { get; set; } = string.Empty;

 
        public List<string> BackupPackges { get; set; } = new List<string>();

        public Dictionary<string, string> SystemProperties { get; set; } = new();

        public Dictionary<string, string>? GmailInfo { get; set; } = new();

    
        public TopUpInfo TopUpInfo { get; set; } = new();

   
        public SimProperty SimProperty { get; set; } = new SimProperty();

     
        public string GoogleEmail { get; set; } = string.Empty;

        public string Packages { get; set; } = string.Empty;

        public string SerialNo { get; set; } = string.Empty;

      
        public string Imei { get; set; } = string.Empty;

      
        public List<LicenseDevice>? Licenses { get; set; }

 
        public string Note { get; set; } = "";

     
        public string WifiSSID { get; set; } = string.Empty;

   
        public string Name { get; set; } = string.Empty;


        public string Baseband { get; set; } = string.Empty;

    
        public string Bootloader { get; set; } = string.Empty;


        public string Model { get; set; } = string.Empty;

  
        public string Board { get; set; } = string.Empty;

        public string Hardware { get; set; } = string.Empty;

     
        public string Manufacturer { get; set; } = string.Empty;

    
        public string Brand { get; set; } = string.Empty;

        public string Product { get; set; } = "lineage_tissot";

        public string Platform { get; set; } = "msm8953";

     
        public string Imei1 { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;

 
        public string PhoneMacAddress { get; set; } = string.Empty;

    
        public string WifiMacAddress { get; set; } = string.Empty;

        public string BSSID { get; set; } = string.Empty;

     
        public string Latitude { get; set; } = string.Empty;

      
        public string Longitude { get; set; } = string.Empty;

     
        public string Altitude { get; set; } = string.Empty;

        public string Timezone { get; set; } = string.Empty;

   
        public string CountryCode { get; set; } = string.Empty;

        public string Language { get; set; } = string.Empty;

        public string LocaleLanguage { get; set; } = string.Empty;

        public string LocaleCountry { get; set; } = string.Empty;
        public string BlueToothMacAddress { get; set; } = string.Empty;

     
        public string RadioVersion { get; set; } = string.Empty;

      
        public string AndroidId { get; set; } = string.Empty;

    
        public string Fingerprint { get; set; } = string.Empty;

       
        public string Release { get; set; } = string.Empty;

     
        public string SDK { get; set; } = "28";

        public string SecurityPath { get; set; } = string.Empty;

   
        public string BuildHost { get; set; } = string.Empty;

    
        public string BuildId { get; set; } = string.Empty;

  
        public string BuildDisplayId { get; set; } = string.Empty;

        public string BuildIncremental { get; set; } = string.Empty;

   
        public string BuildDescription { get; set; } = string.Empty;

        public string BuildDate { get; set; } = string.Empty;

        public string BuildDateUtc { get; set; } = string.Empty;

      
        public string BuildFlavor { get; set; } = string.Empty;

      
        public string ICCID { get; set; } = string.Empty;

   
        public string EID { get; set; } = string.Empty;

        public string IMSI { get; set; } = string.Empty;

   
        public string SimPhoneNumber { get; set; } = string.Empty;


        public string SimOperatorNumeric { get; set; } = string.Empty;

    
        public string SimOperatorCountry { get; set; } = string.Empty;

      
        public string SimOperatorName { get; set; } = string.Empty;

  
        public string GLVendor { get; set; } = "ARM";

     
        public string GLRenderer { get; set; } = "Mali-G72";

  
        public string Gaid { get; set; } = string.Empty;

  
        public string Gsf { get; set; } = string.Empty;

     
        public string Gpu { get; set; } = string.Empty;

     
        public string Safety_net { get; set; } = string.Empty;


        [JsonIgnore]
        public string Tags { get; set; } = "release-keys";

    
        [JsonPropertyName("is_uninstall")]
        public bool IsUnInstallOnChanger { get; set; }

    
        [JsonPropertyName("uninstall_packages")]
        public string[] Uninstall_Packages { get; set; } = new string[0];

        public int Index { get; set; }

      
        public bool IsHasRemoteScreen { get; set; }

        
        public string CurrentSocks { get; set; } = string.Empty;

        public object Clone()
        {
            return base.MemberwiseClone();
        }

        public class UID3rdPackage
        {

            public string PackageName { get; set; } = string.Empty;


            public string UID { get; set; } = string.Empty;
        }
    }
}
