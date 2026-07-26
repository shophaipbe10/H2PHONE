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

   
        public string BackupNote { get; set; }

   
        public bool HasSimCardInserted { get; set; }

    
        public DeviceStatus Status { get; set; }

    
        public DeviceActionStatus ActionStatus { get; set; }

     
        public string DeviceId { get; set; }


        public bool IsChecked { get; set; } = true;

        public PhoneType PhoneType { get; set; }


        public int OriginOS { get; set; }

    
        public string PassSafetyNetStr { get; set; } = string.Empty;

 
        public List<string> BackupPackges { get; set; } = new List<string>();

        public Dictionary<string, string> SystemProperties { get; set; }

        public Dictionary<string, string> GmailInfo { get; set; }

    
        public TopUpInfo TopUpInfo { get; set; }

   
        public SimProperty SimProperty { get; set; } = new SimProperty();

     
        public string GoogleEmail { get; set; }

        public string Packages { get; set; }

        public string SerialNo { get; set; }

      
        public string Imei { get; set; }

      
        public LicensesModel Licenses { get; set; }

 
        public string Note { get; set; } = "";

     
        public string WifiSSID { get; set; }

   
        public string Name { get; set; }


        public string Baseband { get; set; }

    
        public string Bootloader { get; set; }


        public string Model { get; set; }

  
        public string Board { get; set; }

        public string Hardware { get; set; }

     
        public string Manufacturer { get; set; }

    
        public string Brand { get; set; }

        public string Product { get; set; } = "lineage_tissot";

        public string Platform { get; set; } = "msm8953";

     
        public string Imei1 { get; set; }

        public string Code { get; set; }

 
        public string PhoneMacAddress { get; set; }

    
        public string WifiMacAddress { get; set; }

        public string BSSID { get; set; }

     
        public string Latitude { get; set; }

      
        public string Longitude { get; set; }

     
        public string Altitude { get; set; }

        public string Timezone { get; set; }

   
        public string CountryCode { get; set; }

        public string Language { get; set; } 

        public string LocaleLanguage { get; set; }

        public string LocaleCountry { get; set; } 
        public string BlueToothMacAddress { get; set; }

     
        public string RadioVersion { get; set; }

      
        public string AndroidId { get; set; }

    
        public string Fingerprint { get; set; }

       
        public string Release { get; set; }

     
        public string SDK { get; set; } = "28";

        public string SecurityPath { get; set; }

   
        public string BuildHost { get; set; }

    
        public string BuildId { get; set; }

  
        public string BuildDisplayId { get; set; }

        public string BuildIncremental { get; set; }

   
        public string BuildDescription { get; set; }

        public string BuildDate { get; set; }

        public string BuildDateUtc { get; set; }

      
        public string BuildFlavor { get; set; }

      
        public string ICCID { get; set; }

   
        public string EID { get; set; }

        public string IMSI { get; set; }

   
        public string SimPhoneNumber { get; set; }


        public string SimOperatorNumeric { get; set; }

    
        public string SimOperatorCountry { get; set; }

      
        public string SimOperatorName { get; set; }

  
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

        public bool IsActive()
        {
            bool flag = this.Status != DeviceStatus.Offline && this.Licenses != null;
            bool result;
            if (flag)
            {
                result = this.Licenses.Licenses.Exists((License lic) => !string.IsNullOrEmpty(lic.Type));
            }
            else
            {
                result = false;
            }
            return result;
        }

        public bool IsHasLiscense()
        {
            bool flag = this.Licenses != null;
            bool result;
            if (flag)
            {
                result = this.Licenses.Licenses.Exists((License lic) => !string.IsNullOrEmpty(lic.Type));
            }
            else
            {
                result = false;
            }
            return result;
        }

        public object Clone()
        {
            return base.MemberwiseClone();
        }

        public class UID3rdPackage
        {

            public string PackageName { get; set; }


            public string UID { get; set; }
        }
    }
}
