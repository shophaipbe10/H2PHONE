using H2PHONE.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.BuildProp
{
    public class BuildProp9
    {
        private object random = new Random();
        public Dictionary<string, string> info;
        public BuildProp9(DeviceModel deviceModel)
        {
            info = new Dictionary<string, string>();
            string lineageOsVersion = (string)this.generateLineageOsVersion();
            info.Add(BuildKeys.Common.DEBUGGABLE, "0");
            info.Add(BuildKeys.Common.COM_GOOGLE_CLIENTIDBASE, "android-" + deviceModel.Manufacturer);
            info.Add(BuildKeys.Common.PRODUCT_BRAND, deviceModel.Manufacturer);
            info.Add(BuildKeys.Common.PRODUCT_MODEL, deviceModel.Model);
            info.Add(BuildKeys.Common.PRODUCT_MANUFACTURER, deviceModel.Manufacturer);
            info.Add(BuildKeys.Common.PRODUCT_DEVICE, deviceModel.Code);
            info.Add(BuildKeys.Common.OMNI_DEVICE, deviceModel.Code);
            info.Add(BuildKeys.Common.OMNI_VERSION, deviceModel.BuildDescription);
            info.Add(BuildKeys.BootImage.BUILD_DATE, deviceModel.BuildDate);
            info.Add(BuildKeys.Common.BUILD_DATE, deviceModel.BuildDate);
            info.Add(BuildKeys.BootImage.BUILD_DATE_UTC, deviceModel.BuildDateUtc);
            info.Add(BuildKeys.Common.BUILD_DATE_UTC, deviceModel.BuildDateUtc);
            info.Add(BuildKeys.BootImage.BUILD_FINGERPRINT, deviceModel.Fingerprint);
            info.Add(BuildKeys.Common.BUILD_FINGERPRINT, deviceModel.Fingerprint);
            info.Add(BuildKeys.Common.BUILD_ID, deviceModel.BuildId);
            info.Add(BuildKeys.Common.BUILD_DISPLAY_ID, deviceModel.BuildDisplayId);
            info.Add(BuildKeys.Common.MODVERSION, deviceModel.BuildDescription);
            info.Add(BuildKeys.Common.BUILD_TAGS, "release-keys");
            info.Add(BuildKeys.Common.BUILD_TYPE, "user");
            info.Add(BuildKeys.Common.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental);
            info.Add(BuildKeys.Common.BUILD_VERSION_RELEASE, deviceModel.Release);
            info.Add(BuildKeys.Common.PRODUCT_NAME, deviceModel.Product);
            info.Add(BuildKeys.Common.BUILD_VERSION_SECURITY_PATCH, deviceModel.SecurityPath);
            info.Add(BuildKeys.Common.BUILD_USER, "user");
            info.Add(BuildKeys.Common.BUILD_HOST, deviceModel.BuildHost);
            info.Add(BuildKeys.Common.BUILD_FLAVOR, deviceModel.BuildFlavor);
            info.Add(BuildKeys.Common.BUILD_PRODUCT, deviceModel.Code);
            info.Add(BuildKeys.Common.BUILD_DESCRIPTION, deviceModel.BuildDescription);
            info.Add(BuildKeys.Common.BOOT_EM_MODEL, deviceModel.Model);
            info.Add(BuildKeys.Common.BOOTLOADER, deviceModel.Bootloader);
            info.Add(BuildKeys.Common.BOOT_BOOTLOADER, deviceModel.Bootloader);
            info.Add(BuildKeys.Common.BASEBAND, deviceModel.Baseband);
            info.Add(BuildKeys.Common.GSM_VERSION_BASEBAND, deviceModel.Baseband);
            info.Add(BuildKeys.Common.BOOT_SERIALNO, deviceModel.SerialNo);
            info.Add(BuildKeys.Common.SERIALNO, deviceModel.SerialNo);
            info.Add(BuildKeys.Common.BOOT_HARDWARE, deviceModel.Hardware);
            info.Add(BuildKeys.Common.HARDWARE, deviceModel.Hardware);
            info.Add(BuildKeys.Odm.BRAND, deviceModel.Manufacturer);
            info.Add(BuildKeys.Odm.MODEL, deviceModel.Model);
            info.Add(BuildKeys.Odm.MANUFACTURER, deviceModel.Manufacturer);
            info.Add(BuildKeys.Odm.DEVICE, deviceModel.Code);
            info.Add(BuildKeys.Odm.BUILD_DATE, deviceModel.BuildDate);
            info.Add(BuildKeys.Odm.BUILD_DATE_UTC, deviceModel.BuildDateUtc);
            info.Add(BuildKeys.Odm.BUILD_FINGERPRINT, deviceModel.Fingerprint);
            info.Add(BuildKeys.Odm.BUILD_ID, deviceModel.BuildId);
            info.Add(BuildKeys.Odm.BUILD_TAGS, "release-keys");
            info.Add(BuildKeys.Odm.BUILD_TYPE, "user");
            info.Add(BuildKeys.Odm.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental);
            info.Add(BuildKeys.Odm.BUILD_VERSION_RELEASE, deviceModel.Release);
            info.Add(BuildKeys.Odm.NAME, deviceModel.Product);
            info.Add(BuildKeys.System.BRAND, deviceModel.Manufacturer);
            info.Add(BuildKeys.System.MODEL, deviceModel.Model);
            info.Add(BuildKeys.System.MANUFACTURER, deviceModel.Manufacturer);
            info.Add(BuildKeys.System.DEVICE, deviceModel.Code);
            info.Add(BuildKeys.Common.LINEAGE_DEVICE, deviceModel.Code);
            info.Add(BuildKeys.System.BUILD_DATE, deviceModel.BuildDate);
            info.Add(BuildKeys.System.BUILD_DATE_UTC, deviceModel.BuildDateUtc);
            info.Add(BuildKeys.System.BUILD_FINGERPRINT, deviceModel.Fingerprint);
            info.Add(BuildKeys.System.BUILD_ID, deviceModel.BuildId);
            info.Add(BuildKeys.System.BUILD_TAGS, "release-keys");
            info.Add(BuildKeys.System.BUILD_TYPE, "user");
            info.Add(BuildKeys.System.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental);
            info.Add(BuildKeys.System.BUILD_VERSION_RELEASE, deviceModel.Release);
            info.Add(BuildKeys.System.NAME, deviceModel.Product);
            info.Add(BuildKeys.Common.LINEAGE_VERSION, lineageOsVersion + "-" + deviceModel.Code);
            info.Add(BuildKeys.Common.LINEAGE_DISPLAY_VERSION, lineageOsVersion + "-" + deviceModel.Code);
            info.Add(BuildKeys.Common.LINEAGE_RELEASETYPE, "OFFICIAL");
            info.Add(BuildKeys.Common.LINEAGE_BOOTLOADER, deviceModel.Bootloader);
            info.Add(BuildKeys.Common.LINEAGE_GSM_VERSION_BASEBAND, deviceModel.Baseband);
            info.Add(BuildKeys.Vendor.BRAND, deviceModel.Manufacturer);
            info.Add(BuildKeys.Vendor.MODEL, deviceModel.Model);
            info.Add(BuildKeys.Vendor.MANUFACTURER, deviceModel.Manufacturer);
            info.Add(BuildKeys.Vendor.DEVICE, deviceModel.Code);
            info.Add(BuildKeys.Vendor.BUILD_DATE, deviceModel.BuildDate);
            info.Add(BuildKeys.Vendor.BUILD_DATE_UTC, deviceModel.BuildDateUtc);
            info.Add(BuildKeys.Vendor.BUILD_FINGERPRINT, deviceModel.Fingerprint);
            info.Add(BuildKeys.Vendor.BUILD_ID, deviceModel.BuildId);
            info.Add(BuildKeys.Vendor.BUILD_TAGS, "release-keys");
            info.Add(BuildKeys.Vendor.BUILD_TYPE, "user");
            info.Add(BuildKeys.Vendor.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental);
            info.Add(BuildKeys.Vendor.BUILD_VERSION_RELEASE, deviceModel.Release);
            info.Add(BuildKeys.Vendor.NAME, deviceModel.Product);
            info.Add(BuildKeys.Vendor.BUILD_SECURITY_PATCH, deviceModel.SecurityPath);
            info.Add(BuildKeys.Common.PRODUCT_BOARD, deviceModel.Board);
                        if (!string.IsNullOrEmpty(deviceModel.WifiMacAddress))
            {
                info.Add(BuildKeys.Common.LINEAGE_WIFI, deviceModel.WifiMacAddress);
                info.Add(BuildKeys.Common.LINEAGE_BLUETOOTH, deviceModel.BlueToothMacAddress);
            }
                        if (!string.IsNullOrEmpty(deviceModel.WifiSSID))
            {
                info.Add(BuildKeys.Common.LINEAGE_SSID, deviceModel.WifiSSID);
                info.Add(BuildKeys.Common.LINEAGE_BSSID, deviceModel.WifiMacAddress);
            }
        }
        private object generateLineageOsVersion()
        {
            return string.Format("16.0-{0}-OFFICIAL", new DateTime(2020, 1, 1).Add(new TimeSpan(((Random)this.random).Next(0, 300), ((Random)this.random).Next(0, 24), ((Random)this.random).Next(0, 60), ((Random)this.random).Next(0, 40))).ToString("yyyyMMdd"));
        }
      
    }
}
