using H2PHONE.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.BuildProp
{
    public class BuildProp10
    {
        public Dictionary<string, string> info;
        public BuildProp10(DeviceModel deviceModel)
        {
            info = new Dictionary<string, string>();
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
            info.Add(BuildKeys.Common.LINEAGE_VERSION, deviceModel.BuildDisplayId);
            info.Add(BuildKeys.Common.LINEAGE_DISPLAY_VERSION, deviceModel.BuildDisplayId);
            info.Add(BuildKeys.Common.LINEAGE_RELEASETYPE, "OFFICIAL");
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
            info.Add(BuildKeys.Common.BOARD_PLATFORM, deviceModel.Platform);
            info.Add(BuildKeys.Common.INIT_SVC_CASS, "running");
            info.Add(BuildKeys.Common.INIT_SVC_VAULTKEEPER_HAL, "running");
            info.Add(BuildKeys.Common.RIL_ICC_TYPE0, "0");
        }
        
    }
}
