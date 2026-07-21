using H2PHONE.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.BuildProp.V2
{
    public class BuildProp9V2
    {
        // Token: 0x06000130 RID: 304 RVA: 0x000105CC File Offset: 0x0000E7CC
        public BuildProp9V2(DeviceModel deviceModel)
        {
            this.info = new Dictionary<string, string>();
            string str = (string)this.generateLineageOsVersion();
            this.info.Add("ro.debuggable", "0");
            this.info.Add("ro.com.google.clientidbase", "android-" + deviceModel.Manufacturer);
            this.info.Add("ro.product.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.model", deviceModel.Model);
            this.info.Add("ro.product.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.device", deviceModel.Code);
            this.info.Add("ro.omni.device", deviceModel.Code);
            this.info.Add("ro.omni.version", deviceModel.BuildDescription);
            this.info.Add("ro.bootimage.build.date", deviceModel.BuildDate);
            this.info.Add("ro.build.date", deviceModel.BuildDate);
            this.info.Add("ro.bootimage.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.bootimage.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.build.id", deviceModel.BuildId);
            this.info.Add("ro.build.display.id", deviceModel.BuildDisplayId);
            this.info.Add("ro.modversion", deviceModel.BuildDescription);
            this.info.Add("ro.build.tags", "release-keys");
            this.info.Add("ro.build.type", "user");
            this.info.Add("ro.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.build.version.release", deviceModel.Release);
            this.info.Add("ro.product.name", deviceModel.Product);
            this.info.Add("ro.build.version.security_patch", deviceModel.SecurityPath);
            this.info.Add("ro.build.user", "user");
            this.info.Add("ro.build.host", deviceModel.BuildHost);
            this.info.Add("ro.build.flavor", deviceModel.BuildFlavor);
            this.info.Add("ro.build.product", deviceModel.Code);
            this.info.Add("ro.build.description", deviceModel.BuildDescription);
            this.info.Add("ro.boot.em.model", deviceModel.Model);
            this.info.Add("ro.bootloader", deviceModel.Bootloader);
            this.info.Add("ro.boot.bootloader", deviceModel.Bootloader);
            this.info.Add("ro.baseband", deviceModel.Baseband);
            this.info.Add("gsm.version.baseband", deviceModel.Baseband);
            this.info.Add("ro.boot.serialno", deviceModel.SerialNo);
            this.info.Add("ro.serialno", deviceModel.SerialNo);
            this.info.Add("ro.boot.hardware", deviceModel.Hardware);
            this.info.Add("ro.hardware", deviceModel.Hardware);
            this.info.Add("ro.product.odm.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.odm.model", deviceModel.Model);
            this.info.Add("ro.product.odm.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.odm.device", deviceModel.Code);
            this.info.Add("ro.odm.build.date", deviceModel.BuildDate);
            this.info.Add("ro.odm.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.odm.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.odm.build.id", deviceModel.BuildId);
            this.info.Add("ro.odm.build.tags", "release-keys");
            this.info.Add("ro.odm.build.type", "user");
            this.info.Add("ro.odm.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.odm.build.version.release", deviceModel.Release);
            this.info.Add("ro.product.odm.name", deviceModel.Product);
            this.info.Add("ro.product.system.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.system.model", deviceModel.Model);
            this.info.Add("ro.product.system.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.system.device", deviceModel.Code);
            this.info.Add("ro.lineage.device", deviceModel.Code);
            this.info.Add("ro.system.build.date", deviceModel.BuildDate);
            this.info.Add("ro.system.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.system.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.system.build.id", deviceModel.BuildId);
            this.info.Add("ro.system.build.tags", "release-keys");
            this.info.Add("ro.system.build.type", "user");
            this.info.Add("ro.system.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.system.build.version.release", deviceModel.Release);
            this.info.Add("ro.product.system.name", deviceModel.Product);
            this.info.Add("ro.lineage.version", str + "-" + deviceModel.Code);
            this.info.Add("ro.lineage.display.version", str + "-" + deviceModel.Code);
            this.info.Add("ro.lineage.releasetype", "OFFICIAL");
            this.info.Add("ro.lineage.bootloader", deviceModel.Bootloader);
            this.info.Add("ro.lineage.gsm.version.baseband", deviceModel.Baseband);
            this.info.Add("ro.product.vendor.brand", deviceModel.Manufacturer);
            this.info.Add("ro.product.vendor.model", deviceModel.Model);
            this.info.Add("ro.product.vendor.manufacturer", deviceModel.Manufacturer);
            this.info.Add("ro.product.vendor.device", deviceModel.Code);
            this.info.Add("ro.vendor.build.date", deviceModel.BuildDate);
            this.info.Add("ro.vendor.build.date.utc", deviceModel.BuildDateUtc);
            this.info.Add("ro.vendor.build.fingerprint", deviceModel.Fingerprint);
            this.info.Add("ro.vendor.build.id", deviceModel.BuildId);
            this.info.Add("ro.vendor.build.tags", "release-keys");
            this.info.Add("ro.vendor.build.type", "user");
            this.info.Add("ro.vendor.build.version.incremental", deviceModel.BuildIncremental);
            this.info.Add("ro.vendor.build.version.release", deviceModel.Release);
            this.info.Add("ro.product.vendor.name", deviceModel.Product);
            this.info.Add("ro.vendor.build.security_patch", deviceModel.SecurityPath);
            this.info.Add("ro.product.board", deviceModel.Board);
            bool flag = !string.IsNullOrEmpty(deviceModel.WifiMacAddress);
            if (flag)
            {
                this.info.Add("ro.lineage.wifi", deviceModel.WifiMacAddress);
                this.info.Add("ro.lineage.bluetooth", deviceModel.BlueToothMacAddress);
            }
            bool flag2 = !string.IsNullOrEmpty(deviceModel.WifiSSID);
            if (flag2)
            {
                this.info.Add("ro.lineage.SSID", deviceModel.WifiSSID);
                this.info.Add("ro.lineage.BSSID", deviceModel.WifiMacAddress);
            }
        }

        // Token: 0x06000131 RID: 305 RVA: 0x00010E28 File Offset: 0x0000F028
        private object generateLineageOsVersion()
        {
            return string.Format("16.0-{0}-OFFICIAL", new DateTime(2020, 1, 1).Add(new TimeSpan(((Random)this.random).Next(0, 300), ((Random)this.random).Next(0, 24), ((Random)this.random).Next(0, 60), ((Random)this.random).Next(0, 40))).ToString("yyyyMMdd"));
        }

        // Token: 0x0400006B RID: 107
        private object random = new Random();

        // Token: 0x0400006C RID: 108
        public Dictionary<string, string> info;
    }
}
