using H2.Server.Android.Services.RandomInfo;
using H2.Server.Android.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.BuildProp
{
    public class BuildProp9
    {
        private object random = new Random();
        public Dictionary<string, string> info;
        public BuildProp9(DeviceModel deviceModel)
        {
            string lineageOsVersion = (string)this.GenerateLineageOsVersion();
            info = new Dictionary<string, string>
            {
                { BuildKeys.Common.SOC_MODEL, deviceModel.Platform },
                { BuildKeys.Common.SOC_MANUFACTURER, RandomService.GetSocManufacturer(deviceModel.Platform, deviceModel.Manufacturer) },
                { BuildKeys.Common.DEBUGGABLE, "0" },
                { BuildKeys.Common.COM_GOOGLE_CLIENTIDBASE, "android-" + deviceModel.Manufacturer },
                { BuildKeys.Common.PRODUCT_BRAND, deviceModel.Manufacturer },
                { BuildKeys.Common.PRODUCT_MODEL, deviceModel.Model },
                { BuildKeys.Common.PRODUCT_MANUFACTURER, deviceModel.Manufacturer },
                { BuildKeys.Common.PRODUCT_DEVICE, deviceModel.Code },
                { BuildKeys.Common.OMNI_DEVICE, deviceModel.Code },
                { BuildKeys.Common.OMNI_VERSION, deviceModel.BuildDescription },
                { BuildKeys.BootImage.BUILD_DATE, deviceModel.BuildDate },
                { BuildKeys.Common.BUILD_DATE, deviceModel.BuildDate },
                { BuildKeys.BootImage.BUILD_DATE_UTC, deviceModel.BuildDateUtc },
                { BuildKeys.Common.BUILD_DATE_UTC, deviceModel.BuildDateUtc },
                { BuildKeys.BootImage.BUILD_FINGERPRINT, deviceModel.Fingerprint },
                { BuildKeys.Common.BUILD_FINGERPRINT, deviceModel.Fingerprint },
                { BuildKeys.Common.BUILD_ID, deviceModel.BuildId },
                { BuildKeys.Common.BUILD_DISPLAY_ID, deviceModel.BuildDisplayId },
                { BuildKeys.Common.MODVERSION, deviceModel.BuildDescription },
                { BuildKeys.Common.BUILD_TAGS, "release-keys" },
                { BuildKeys.Common.BUILD_TYPE, "user" },
                { BuildKeys.Common.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental },
                { BuildKeys.Common.BUILD_VERSION_RELEASE, deviceModel.Release },
                { BuildKeys.Common.PRODUCT_NAME, deviceModel.Product },
                { BuildKeys.Common.BUILD_VERSION_SECURITY_PATCH, deviceModel.SecurityPath },
                { BuildKeys.Common.BUILD_USER, "user" },
                { BuildKeys.Common.BUILD_HOST, deviceModel.BuildHost },
                { BuildKeys.Common.BUILD_FLAVOR, deviceModel.BuildFlavor },
                { BuildKeys.Common.BUILD_PRODUCT, deviceModel.Code },
                { BuildKeys.Common.BUILD_DESCRIPTION, deviceModel.BuildDescription },
                { BuildKeys.Common.BOOT_EM_MODEL, deviceModel.Model },
                { BuildKeys.Common.BOOTLOADER, deviceModel.Bootloader },
                { BuildKeys.Common.BOOT_BOOTLOADER, deviceModel.Bootloader },
                { BuildKeys.Common.BASEBAND, deviceModel.Baseband },
                { BuildKeys.Common.GSM_VERSION_BASEBAND, deviceModel.Baseband },
                { BuildKeys.Common.BOOT_SERIALNO, deviceModel.SerialNo },
                { BuildKeys.Common.SERIALNO, deviceModel.SerialNo },
                { BuildKeys.Common.BOOT_HARDWARE, deviceModel.Hardware },
                { BuildKeys.Common.HARDWARE, deviceModel.Hardware },
                { BuildKeys.Odm.BRAND, deviceModel.Manufacturer },
                { BuildKeys.Odm.MODEL, deviceModel.Model },
                { BuildKeys.Odm.MANUFACTURER, deviceModel.Manufacturer },
                { BuildKeys.Odm.DEVICE, deviceModel.Code },
                { BuildKeys.Odm.BUILD_DATE, deviceModel.BuildDate },
                { BuildKeys.Odm.BUILD_DATE_UTC, deviceModel.BuildDateUtc },
                { BuildKeys.Odm.BUILD_FINGERPRINT, deviceModel.Fingerprint },
                { BuildKeys.Odm.BUILD_ID, deviceModel.BuildId },
                { BuildKeys.Odm.BUILD_TAGS, "release-keys" },
                { BuildKeys.Odm.BUILD_TYPE, "user" },
                { BuildKeys.Odm.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental },
                { BuildKeys.Odm.BUILD_VERSION_RELEASE, deviceModel.Release },
                { BuildKeys.Odm.NAME, deviceModel.Product },
                { BuildKeys.System.BRAND, deviceModel.Manufacturer },
                { BuildKeys.System.MODEL, deviceModel.Model },
                { BuildKeys.System.MANUFACTURER, deviceModel.Manufacturer },
                { BuildKeys.System.DEVICE, deviceModel.Code },
                { BuildKeys.Common.LINEAGE_DEVICE, deviceModel.Code },
                { BuildKeys.System.BUILD_DATE, deviceModel.BuildDate },
                { BuildKeys.System.BUILD_DATE_UTC, deviceModel.BuildDateUtc },
                { BuildKeys.System.BUILD_FINGERPRINT, deviceModel.Fingerprint },
                { BuildKeys.System.BUILD_ID, deviceModel.BuildId },
                { BuildKeys.System.BUILD_TAGS, "release-keys" },
                { BuildKeys.System.BUILD_TYPE, "user" },
                { BuildKeys.System.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental },
                { BuildKeys.System.BUILD_VERSION_RELEASE, deviceModel.Release },
                { BuildKeys.System.NAME, deviceModel.Product },
                { BuildKeys.Common.LINEAGE_VERSION, lineageOsVersion + "-" + deviceModel.Code },
                { BuildKeys.Common.LINEAGE_DISPLAY_VERSION, lineageOsVersion + "-" + deviceModel.Code },
                { BuildKeys.Common.LINEAGE_RELEASETYPE, "OFFICIAL" },
                { BuildKeys.Common.LINEAGE_BOOTLOADER, deviceModel.Bootloader },
                { BuildKeys.Common.LINEAGE_GSM_VERSION_BASEBAND, deviceModel.Baseband },
                { BuildKeys.Vendor.BRAND, deviceModel.Manufacturer },
                { BuildKeys.Vendor.MODEL, deviceModel.Model },
                { BuildKeys.Vendor.MANUFACTURER, deviceModel.Manufacturer },
                { BuildKeys.Vendor.DEVICE, deviceModel.Code },
                { BuildKeys.Vendor.BUILD_DATE, deviceModel.BuildDate },
                { BuildKeys.Vendor.BUILD_DATE_UTC, deviceModel.BuildDateUtc },
                { BuildKeys.Vendor.BUILD_FINGERPRINT, deviceModel.Fingerprint },
                { BuildKeys.Vendor.BUILD_ID, deviceModel.BuildId },
                { BuildKeys.Vendor.BUILD_TAGS, "release-keys" },
                { BuildKeys.Vendor.BUILD_TYPE, "user" },
                { BuildKeys.Vendor.BUILD_VERSION_INCREMENTAL, deviceModel.BuildIncremental },
                { BuildKeys.Vendor.BUILD_VERSION_RELEASE, deviceModel.Release },
                { BuildKeys.Vendor.NAME, deviceModel.Product },
                { BuildKeys.Vendor.BUILD_SECURITY_PATCH, deviceModel.SecurityPath },
                { BuildKeys.Common.PRODUCT_BOARD, deviceModel.Board },
            };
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
        private object GenerateLineageOsVersion()
        {
            return string.Format("16.0-{0}-OFFICIAL", new DateTime(2020, 1, 1).Add(new TimeSpan(((Random)this.random).Next(0, 300), ((Random)this.random).Next(0, 24), ((Random)this.random).Next(0, 60), ((Random)this.random).Next(0, 40))).ToString("yyyyMMdd"));
        }

    }
}
