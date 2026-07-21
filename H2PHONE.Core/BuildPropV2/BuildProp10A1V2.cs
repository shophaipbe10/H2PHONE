using H2PHONE.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.BuildProp.V2
{
    public class BuildProp10A1V2
    {
        // Token: 0x0600012C RID: 300 RVA: 0x0000DFCC File Offset: 0x0000C1CC
        public BuildProp10A1V2(DeviceModel deviceModel)
        {
            this.info = new Dictionary<string, string>();
            this.info.Add("ro.debuggable", "1");
            this.info.Add("ro.product.board", deviceModel.Board);
            this.info.Add("ro.baseband", deviceModel.Baseband);
            this.info.Add("ro.boot.bootloader", deviceModel.Bootloader);
            this.info.Add("ro.hardware", deviceModel.Hardware);
            this.info.Add("ro.boot.hardware", deviceModel.Hardware);
            this.info.Add("ro.bootimage.build.date", deviceModel.BuildDate);
            this.info.Add("ro.bootimage.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.bootimage.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.bootloader", deviceModel.Bootloader);
            this.info.Add("ro.build.date", deviceModel.BuildDate);
            this.info.Add("ro.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.build.display.id", deviceModel.BuildDisplayId);
            this.info.Add("ro.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.build.flavor", deviceModel.BuildFlavor);
            this.info.Add("ro.build.host", deviceModel.BuildHost);
            this.info.Add("ro.build.id", deviceModel.BuildId);
            this.info.Add("ro.build.product", deviceModel.Code);
            this.info.Add("ro.build.tags", "release-keys");
            this.info.Add("ro.build.type", "user");
            this.info.Add("ro.build.user", "user");
            this.info.Add("ro.build.description", deviceModel.BuildDescription);
            this.info.Add("ro.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.build.version.release", deviceModel.Release);
            this.info.Add("ro.build.version.security_patch", deviceModel.SecurityPath);
            this.info.Add("ro.com.google.clientidbase", "android-" + deviceModel.Manufacturer);
            this.info.Add("ro.modversion", deviceModel.BuildDisplayId);
            this.info.Add("ro.odm.build.date", deviceModel.BuildDate);
            this.info.Add("ro.odm.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.odm.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.odm.build.id", deviceModel.BuildId);
            this.info.Add("ro.odm.build.tags", "release-keys");
            this.info.Add("ro.odm.build.type", "user");
            this.info.Add("ro.odm.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.odm.build.version.release", deviceModel.Release);
            this.info.Add("ro.omni.device", deviceModel.Code);
            this.info.Add("ro.omni.version", deviceModel.BuildDescription);
            this.info.Add("ro.product.build.version.release", deviceModel.Release);
            this.info.Add("ro.build.version.release_or_codename", deviceModel.Release);
            this.info.Add("ro.product.build.version.release_or_codename", deviceModel.Release);
            this.info.Add("ro.product.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.product.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.product.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.device", deviceModel.Code);
            this.info.Add("ro.product.product.device", deviceModel.Code);
            this.info.Add("ro.product.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.product.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.model", deviceModel.Model);
            this.info.Add("ro.product.product.model", deviceModel.Model);
            this.info.Add("ro.product.name", deviceModel.Product);
            this.info.Add("ro.product.product.name", deviceModel.Product);
            this.info.Add("ro.product.odm.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.odm.device", deviceModel.Code);
            this.info.Add("ro.product.odm.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.odm.model", deviceModel.Model);
            this.info.Add("ro.product.odm.name", deviceModel.Product);
            this.info.Add("ro.product.system.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.system.device", deviceModel.Code);
            this.info.Add("ro.product.system.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.system.model", deviceModel.Model);
            this.info.Add("ro.product.system.name", deviceModel.Product);
            this.info.Add("ro.product.vendor.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.vendor.device", deviceModel.Code);
            this.info.Add("ro.product.vendor.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.vendor.model", deviceModel.Model);
            this.info.Add("ro.product.vendor.name", deviceModel.Product);
            this.info.Add("ro.product.system_ext.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.system_ext.device", deviceModel.Code);
            this.info.Add("ro.product.system_ext.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.system_ext.model", deviceModel.Model);
            this.info.Add("ro.product.system_ext.name", deviceModel.Product);
            this.info.Add("ro.system.build.date", deviceModel.BuildDate);
            this.info.Add("ro.system.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.system.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.system.build.id", deviceModel.BuildId);
            this.info.Add("ro.system.build.tags", "release-keys");
            this.info.Add("ro.system.build.type", "user");
            this.info.Add("ro.system.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.system.build.version.release", deviceModel.Release);
            this.info.Add("ro.system.build.version.release_or_codename", deviceModel.Release);
            this.info.Add("ro.system_ext.build.date", deviceModel.BuildDate);
            this.info.Add("ro.system_ext.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.system_ext.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.system_ext.build.id", deviceModel.BuildId);
            this.info.Add("ro.system_ext.build.tags", "release-keys");
            this.info.Add("ro.system_ext.build.type", "user");
            this.info.Add("ro.system_ext.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.system_ext.build.version.release", deviceModel.Release);
            this.info.Add("ro.system_ext.build.version.release_or_codename", deviceModel.Release);
            this.info.Add("ro.vendor.build.date", deviceModel.BuildDate);
            this.info.Add("ro.vendor.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.vendor.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.vendor.build.id", deviceModel.BuildId);
            this.info.Add("ro.vendor.build.security_patch", deviceModel.SecurityPath);
            this.info.Add("ro.vendor.build.tags", "release-keys");
            this.info.Add("ro.vendor.build.type", "user");
            this.info.Add("ro.vendor.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.vendor.build.version.release", deviceModel.Release);
            this.info.Add("org.pixelexperience.build_date", deviceModel.BuildDate);
            this.info.Add("org.pixelexperience.build_date_utc", deviceModel.BuildDateUtc);
            this.info.Add("org.pixelexperience.build_type", "OFFICIAL");
            this.info.Add("org.pixelexperience.device", deviceModel.Code);
            this.info.Add("org.pixelexperience.version.display", deviceModel.BuildDisplayId);
        }

        // Token: 0x04000067 RID: 103
        public Dictionary<string, string> info;
    }
}
