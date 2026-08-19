using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Models.Devices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2PHONE.Core.BuildProp.V2
{
    public class BuildProp10V2
    {
        public BuildProp10V2(DeviceModel deviceModel)
        {
            this.info = new Dictionary<string, string>
            {
                { "ro.soc.model", deviceModel.Platform },
                { "ro.soc.manufacturer", RandomService.GetSocManufacturer(deviceModel.Platform, deviceModel.Manufacturer) },
                { "ro.debuggable", "0" },
                { "ro.com.google.clientidbase", "android-" + deviceModel.Manufacturer },
                { "ro.product.brand", deviceModel.Manufacturer },
                { "ro.product.model", deviceModel.Model },
                { "ro.product.manufacturer", deviceModel.Manufacturer },
                { "ro.product.device", deviceModel.Code },
                { "ro.omni.device", deviceModel.Code },
                { "ro.omni.version", deviceModel.BuildDescription },
                { "ro.bootimage.build.date", deviceModel.BuildDate },
                { "ro.build.date", deviceModel.BuildDate },
                { "ro.bootimage.build.date.utc", deviceModel.BuildDateUtc },
                { "ro.build.date.utc", deviceModel.BuildDateUtc },
                { "ro.bootimage.build.fingerprint", deviceModel.Fingerprint },
                { "ro.build.fingerprint", deviceModel.Fingerprint },
                { "ro.build.id", deviceModel.BuildId },
                { "ro.build.display.id", deviceModel.BuildDisplayId },
                { "ro.modversion", deviceModel.BuildDescription },
                { "ro.build.tags", "release-keys" },
                { "ro.build.type", "user" },
                { "ro.build.version.incremental", deviceModel.BuildIncremental },
                { "ro.build.version.release", deviceModel.Release },
                { "ro.product.name", deviceModel.Product },
                { "ro.build.version.security_patch", deviceModel.SecurityPath },
                { "ro.build.user", "user" },
                { "ro.build.host", deviceModel.BuildHost },
                { "ro.build.flavor", deviceModel.BuildFlavor },
                { "ro.build.product", deviceModel.Code },
                { "ro.build.description", deviceModel.BuildDescription },
                { "ro.boot.em.model", deviceModel.Model },
                { "ro.bootloader", deviceModel.Bootloader },
                { "ro.boot.bootloader", deviceModel.Bootloader },
                { "ro.baseband", deviceModel.Baseband },
                { "gsm.version.baseband", deviceModel.Baseband },
                { "ro.boot.hardware", deviceModel.Hardware },
                { "ro.hardware", deviceModel.Hardware },
                { "ro.product.odm.brand", deviceModel.Manufacturer },
                { "ro.product.odm.model", deviceModel.Model },
                { "ro.product.odm.manufacturer", deviceModel.Manufacturer },
                { "ro.product.odm.device", deviceModel.Code },
                { "ro.odm.build.date", deviceModel.BuildDate },
                { "ro.odm.build.date.utc", deviceModel.BuildDateUtc },
                { "ro.odm.build.fingerprint", deviceModel.Fingerprint },
                { "ro.odm.build.id", deviceModel.BuildId },
                { "ro.odm.build.tags", "release-keys" },
                { "ro.odm.build.type", "user" },
                { "ro.odm.build.version.incremental", deviceModel.BuildIncremental },
                { "ro.odm.build.version.release", deviceModel.Release },
                { "ro.product.odm.name", deviceModel.Product },
                { "ro.product.system.brand", deviceModel.Manufacturer },
                { "ro.product.system.model", deviceModel.Model },
                { "ro.product.system.manufacturer", deviceModel.Manufacturer },
                { "ro.product.system.device", deviceModel.Code },
                { "ro.lineage.device", deviceModel.Code },
                { "ro.system.build.date", deviceModel.BuildDate },
                { "ro.system.build.date.utc", deviceModel.BuildDateUtc },
                { "ro.system.build.fingerprint", deviceModel.Fingerprint },
                { "ro.system.build.id", deviceModel.BuildId },
                { "ro.system.build.tags", "release-keys" },
                { "ro.system.build.type", "user" },
                { "ro.system.build.version.incremental", deviceModel.BuildIncremental },
                { "ro.system.build.version.release", deviceModel.Release },
                { "ro.product.system.name", deviceModel.Product },
                { "ro.lineage.version", deviceModel.BuildDisplayId },
                { "ro.lineage.display.version", deviceModel.BuildDisplayId },
                { "ro.lineage.releasetype", "OFFICIAL" },
                { "ro.product.vendor.brand", deviceModel.Manufacturer },
                { "ro.product.vendor.model", deviceModel.Model },
                { "ro.product.vendor.manufacturer", deviceModel.Manufacturer },
                { "ro.product.vendor.device", deviceModel.Code },
                { "ro.vendor.build.date", deviceModel.BuildDate },
                { "ro.vendor.build.date.utc", deviceModel.BuildDateUtc },
                { "ro.vendor.build.fingerprint", deviceModel.Fingerprint },
                { "ro.vendor.build.id", deviceModel.BuildId },
                { "ro.vendor.build.tags", "release-keys" },
                { "ro.vendor.build.type", "user" },
                { "ro.vendor.build.version.incremental", deviceModel.BuildIncremental },
                { "ro.vendor.build.version.release", deviceModel.Release },
                { "ro.product.vendor.name", deviceModel.Product },
                { "ro.vendor.build.security_patch", deviceModel.SecurityPath },
                { "ro.product.board", deviceModel.Board },
                { "ro.board.platform", deviceModel.Platform },
                { "init.svc.cass", "running" },
                { "init.svc.vaultkeeper_hal", "running" },
                { "ril.ICC_TYPE0", "0" },
            };
        }

        public Dictionary<string, string> info;
    }
}
