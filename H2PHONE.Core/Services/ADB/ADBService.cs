using Microsoft.VisualBasic;
using H2PHONE.BuildProp;
using H2PHONE.Core.BuildProp;
using H2PHONE.Core.Enums;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Services.Script;
using H2PHONE.Core.Services.Security;
using H2PHONE.Core.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Constants = H2PHONE.Core.Enums.Constants;
using H2PHONE.Core.Models.Proxy;

namespace H2PHONE.Core.Services.ADB
{
    public static class ADBService
    {
        private static string GetAdbPath()
        {
            string adbPath = Path.Combine(AppContext.BaseDirectory, "Resources", "adb.exe");

            if (!File.Exists(adbPath))
            {
                throw new FileNotFoundException("Không tìm thấy adb.exe tại: " + adbPath);
            }

            return adbPath;
        }

        private static string BuildAdbCommand(string commandline, string deviceId = "")
        {
            string adbPath = GetAdbPath();

            if (!string.IsNullOrWhiteSpace(deviceId))
            {
                return string.Format("/C \"\"{0}\" -s {1} {2}\"", adbPath, deviceId, commandline);
            }

            return string.Format("/C \"\"{0}\" {1}\"", adbPath, commandline);
        }

        private static void LogAdbCommand(string commandline, string deviceId = "")
        {
            if (!string.IsNullOrWhiteSpace(deviceId))
            {
                Console.WriteLine("/C adb -s " + deviceId + " " + commandline);
                return;
            }

            Console.WriteLine("/C adb " + commandline);
        }

        private static void WriteMiInfo(
            string deviceId,
            string folderPath,
            string fileName,
            string value,
            bool encrypt = true
        )
        {
            if (string.IsNullOrEmpty(folderPath) || string.IsNullOrEmpty(fileName))
            {
                return;
            }

            string finalValue = encrypt ? AESService.Encrypt(value ?? string.Empty) : value ?? string.Empty;

            ADBService.RunCMDNoReturn(
                $"shell \"printf '{finalValue}' > {folderPath}/{fileName}\"",
                deviceId,
                5000
            );
        }

        private static void RemovePaths(string deviceId, IEnumerable<string> paths, int timeout = 5000)
        {
            foreach (string path in paths)
            {
                ADBService.RunCMDNoReturn($"shell rm -rf {path}", deviceId, timeout);
            }
        }

        private static readonly List<string> SystemStatsPaths = new List<string>
        {
            "/data/system/graphicsstats/*",
            "/data/system/dropbox/*",
            "/data/system/netstats/*",
            "/data/system/procstats/*",
            "/data/system/usagestats/*",
            "/data/system/syncmanager-log/*"
        };

        private static readonly List<string> SystemCleanPaths = new List<string>
        {
            "/data/system/log-files.xml",
            "/data/system/last-header.txt",
            "/data/system/last-fstrim",
            "/data/system/entropy.dat",
            "/data/system/appops.xml",
            "/data/system/cachequota.xml",
            "/data/system/device_policies.xml",
            "/data/system/diskstats_cache.json",
            "/data/system/job",
            "/data/system/notification_log*",
            "/data/system/profiles.xml",
            "/data/system/recoverablekeystore*",
            "/data/system/slice",
            "/data/system/sync",
            "/data/system/watchlist*",
            "/data/system/uiderrors.txt",
            "/data/system/package_cache",
            "/data/misc/keystore/user_0/*"
        };

        public static string getTWRPVersion(string deviceId)
        {
            string commandline = "shell twrp --version";
            string text = string.Empty;
            int num = 10;
            while (string.IsNullOrEmpty(text) && num-- > 0)
            {
                string text2 = ADBService.runCMD(commandline, deviceId);
                string text3 = "twrp version";
                bool flag = text2.ToLower().Contains(text3);
                if (flag)
                {
                    text2 = text2.Replace("\n", string.Empty).Replace("\r", string.Empty);
                    text = text2.Substring(text2.ToLower().IndexOf(text3) + text3.Length + 1);
                }
                bool flag2 = string.IsNullOrEmpty(text);
                if (flag2)
                {
                    Thread.Sleep(500);
                }
            }
            return text;
        }

        public static string runCMD(string commandline, string deviceId)
        {
            LogAdbCommand(commandline, deviceId);

            return CMDProcess.ExecuteCommand(
                BuildAdbCommand(commandline, deviceId),
                0
            );
        }

        public static void RunCMDNoReturn(string commandline, string deviceId, int timeout = 5000)
        {
            LogAdbCommand(commandline, deviceId);

            CMDProcess.ExecuteCommandNoReturn(
                BuildAdbCommand(commandline, deviceId),
                timeout
            );
        }

        public static string runCMD(string commandline, int timeout = 0)
        {
            LogAdbCommand(commandline);

            return CMDProcess.ExecuteCommand(
                BuildAdbCommand(commandline),
                timeout
            );
        }
        public static List<DeviceModel> getAllSerials()
        {
            List<DeviceModel> list = new List<DeviceModel>();
            int num = 0;
            while (list.Count == 0 && num++ < 5)
            {
                string[] array = ADBService.runCMD("devices", 0).Replace("List of devices attached\r\n", string.Empty).Split(new string[]
                {
                    "\n",
                    "\r\n"
                }, StringSplitOptions.RemoveEmptyEntries);
                bool flag = array == null || array.Length == 0;
                if (!flag)
                {
                    string[] array2 = array;
                    foreach (string text in array2)
                    {
                        DeviceStatus deviceStatus = (!text.Contains("device")) ? ((!text.Contains("recovery")) ? DeviceStatus.Offline : DeviceStatus.Recovery) : DeviceStatus.Online;
                        bool flag2 = deviceStatus == DeviceStatus.Online || deviceStatus == DeviceStatus.Recovery;
                        if (flag2)
                        {
                            string deviceId = text.Split(new char[]
                            {
                                '\t'
                            })[0];
                            list.Add(new DeviceModel
                            {
                                DeviceId = deviceId,
                                Status = deviceStatus
                            });
                        }
                    }
                }
            }
            return list;
        }

        public static List<DeviceModel> getCurrentDevices()
        {
            List<DeviceModel> list = new List<DeviceModel>();
            string[] array = ADBService.runCMD("devices", 0).Replace("List of devices attached\r\n", string.Empty).Split(new string[]
            {
                "\n",
                "\r\n"
            }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string text in array)
            {
                DeviceStatus deviceStatus = (!text.Contains("device")) ? ((!text.Contains("recovery")) ? DeviceStatus.Offline : DeviceStatus.Recovery) : DeviceStatus.Online;
                bool flag = deviceStatus == DeviceStatus.Online || deviceStatus == DeviceStatus.Recovery;
                if (flag)
                {
                    string deviceId = text.Split(new char[]
                    {
                        '\t'
                    })[0];

                    if (deviceId.StartsWith("emulator-", StringComparison.OrdinalIgnoreCase))
                        continue;

                    PhoneType phoneTypeV = ADBService.GetPhoneTypeV2(deviceId, deviceStatus);
                    int originOS = ADBService.GetOriginOS(phoneTypeV);
                    string passSafetyNetStr = ADBService.GetPassSafetyNetStr(phoneTypeV);
                    bool flag2 = phoneTypeV > PhoneType.Unknow;
                    if (flag2)
                    {
                        list.Add(new DeviceModel
                        {
                            DeviceId = deviceId,
                            Status = deviceStatus,
                            PhoneType = phoneTypeV,
                            OriginOS = originOS,
                            PassSafetyNetStr = passSafetyNetStr
                        });
                    }
                }
            }
            return list;
        }

        public static DeviceStatus getDeviceStatus(string deviceId)
        {
            bool flag = !ADBService.runCMD("shell getprop", deviceId).Contains("no devices/emulators found");
            DeviceStatus result;
            if (flag)
            {
                result = DeviceStatus.ReadyToChange;
            }
            else
            {
                result = DeviceStatus.Undefined;
            }
            return result;
        }

        public static bool isLoadCompleted(string deviceSerial)
        {
            return ADBService.runCMD("shell getprop sys.boot_completed", deviceSerial).Replace("\r\n", "").Equals("1");
        }

        public static bool isLoadCompleted2(string deviceSerial)
        {
            return ADBService.runCMD("shell getprop init.svc.bootanim", deviceSerial).Replace("\r\n", "").Equals("stopped");
        }

        public static bool hasSimcardInserted(string deviceId)
        {
            return ADBService.runCMD("shell service call phone 78", deviceId).Contains("1");
        }

        public static string getOneAccountGoogle(string deviceId)
        {
            string text = ADBService.runCMD("shell cat /data/system/sync/accounts.xml", deviceId);
            bool flag = string.IsNullOrEmpty(text);
            string result;
            if (flag)
            {
                result = string.Empty;
            }
            else
            {
                try
                {
                    result = XmlService.getGoogleAccountFromXML(text);
                }
                catch (Exception)
                {
                    result = string.Empty;
                }
            }
            return result;
        }

        // Token: 0x06000037 RID: 55 RVA: 0x00002DAC File Offset: 0x00000FAC
        public static List<string> getAllGoogleAccount(string deviceId)
        {
            Regex regex = new Regex("([a-zA-Z0-9]+[a-zA-Z0-9\\.]*[a-zA-Z0-9]+)@(gmail)\\.(com)");
            List<string> list = new List<string>();
            try
            {
                List<string> list2 = ADBService.runCMD("shell \"dumpsys account | grep '@gmail.com, type=com.google}'\"", deviceId).Split(new char[]
                {
                    '\n'
                }).ToList<string>();
                bool flag = list2 != null && list2.Count > 0;
                if (flag)
                {
                    foreach (string input in list2)
                    {
                        Match match = regex.Match(input);
                        bool success = match.Success;
                        if (success)
                        {
                            list.Add(match.Value);
                        }
                    }
                }
            }
            catch
            {
                list = new List<string>();
            }
            return list;
        }

        // Token: 0x06000038 RID: 56 RVA: 0x00002E8C File Offset: 0x0000108C
        public static List<string> get3rdPackagesFromDevice(string deviceId)
        {
            return (from x in ADBService.runCMD("shell pm list packages -3", deviceId).Replace("package:", "").Split(new string[]
            {
                "\n",
                "\r\n"
            }, StringSplitOptions.RemoveEmptyEntries)
                    orderby x
                    select x).ToList<string>();
        }

        // Token: 0x06000039 RID: 57 RVA: 0x00002F00 File Offset: 0x00001100
        public static List<string> getsystemPackagesFromDevice(string deviceId)
        {
            return (from x in ADBService.runCMD("shell pm list packages -s", deviceId).Replace("package:", "").Split(new string[]
            {
                "\n",
                "\r\n"
            }, StringSplitOptions.RemoveEmptyEntries)
                    orderby x
                    select x).ToList<string>();
        }

        // Token: 0x0600003A RID: 58 RVA: 0x00002F74 File Offset: 0x00001174
        public static bool PackageIsInstalled(string package, string deviceId)
        {
            return (from x in ADBService.runCMD("shell pm list packages", deviceId).Replace("package:", "").Split(new string[]
            {
                "\n",
                "\r\n"
            }, StringSplitOptions.RemoveEmptyEntries)
                    orderby x
                    select x).ToList<string>().Any((string x) => x.Equals(package, StringComparison.OrdinalIgnoreCase));
        }

        // Token: 0x0600003B RID: 59 RVA: 0x00003004 File Offset: 0x00001204
        public static Dictionary<string, string> GetSystemProperties(string deviceId)
        {
            Dictionary<string, string> dictionary = new Dictionary<string, string>();
            string[] array = ADBService.runCMD("shell getprop", deviceId).Trim().Split(new string[]
            {
                "\r\n"
            }, StringSplitOptions.None);
            Dictionary<string, string> result;
            try
            {
                string[] array2 = array;
                foreach (string text in array2)
                {
                    bool flag = !string.IsNullOrEmpty(text) && text[0] == '[' && text[text.Length - 1] == ']';
                    if (flag)
                    {
                        string text2 = text.Replace("[", string.Empty).Replace("]", string.Empty);
                        dictionary.Add(text2.Substring(0, text2.IndexOf(":")), text2.Substring(text2.IndexOf(":") + 2));
                    }
                }
                result = dictionary;
            }
            catch (Exception ex)
            {
                throw ex;
            }
            return result;
        }

        // Token: 0x0600003C RID: 60 RVA: 0x00003108 File Offset: 0x00001308
        private static string convertFromResultParcel(string resultParcel)
        {
            IEnumerable<string> values = from c in resultParcel.Split(new string[]
            {
                ".",
                "'"
            }, StringSplitOptions.RemoveEmptyEntries)
                                         where c.Length == 1
                                         select c;
            return string.Join(string.Empty, values);
        }

        // Token: 0x0600003D RID: 61 RVA: 0x00003168 File Offset: 0x00001368
        public static string getPhoneInfo(string deviceId, int infoType, string optional_param = "")
        {
            return ADBService.convertFromResultParcel(ADBService.runCMD(string.Format("shell service call iphonesubinfo {0} {1}", infoType, optional_param), deviceId));
        }

        // Token: 0x0600003E RID: 62 RVA: 0x00003198 File Offset: 0x00001398
        public static void DeleteMiInfo(string deviceId)
        {
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/mi_info\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /system/system/etc/mi_info\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /system/etc/mi_info\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /system_root/system/etc/mi_info\"", deviceId, 5000);
        }

        // Token: 0x0600003F RID: 63 RVA: 0x000031EC File Offset: 0x000013EC
        public static string CreateMiInfo(string deviceId)
        {
            ADBService.DeleteMiInfo(deviceId);
            ADBService.RunCMDNoReturn("shell \"mkdir /system/etc/mi_info\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"mkdir /system_root/system/etc/mi_info\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"mkdir /system/system/etc/mi_info\"", deviceId, 5000);
            return "/system/system/etc/mi_info";
        }

        // Token: 0x06000040 RID: 64 RVA: 0x00003240 File Offset: 0x00001440
        public static string CreateMiInfo(DeviceModel device, bool delete = true)
        {
            if (delete)
            {
                ADBService.DeleteMiInfo(device.DeviceId);
            }
            string result;
            switch (device.PhoneType)
            {
                case PhoneType.XiaoMiA1:
                    ADBService.RunCMDNoReturn("shell \"mkdir /system/system/etc/mi_info\"", device.DeviceId, 5000);
                    result = "/system/system/etc/mi_info";
                    break;
                case PhoneType.SamsungS7:
                case PhoneType.SamsungS9:
                case PhoneType.SamsungS9New:
                case PhoneType.XiaoMiA1New:
                    ADBService.RunCMDNoReturn("shell \"mkdir /system/etc/mi_info\"", device.DeviceId, 5000);
                    result = "/system/etc/mi_info";
                    break;
                case PhoneType.Pixel3a:
                case PhoneType.Pixel3aXL:
                case PhoneType.Pixel3:
                case PhoneType.Pixel3XL:
                case PhoneType.Pixel4:
                case PhoneType.Pixel4XL:
                    ADBService.RunCMDNoReturn("shell \"mkdir /system_root/system/etc/mi_info\"", device.DeviceId, 5000);
                    result = "/system_root/system/etc/mi_info";
                    break;
                default:
                    result = string.Empty;
                    break;
            }
            return result;
        }

        // Token: 0x06000041 RID: 65 RVA: 0x00003304 File Offset: 0x00001504
        public static void FakeInfoROM(string deviceId, DeviceModel device, bool isFakeSIM, bool isFakeWifiMacAddr, bool isFakeDeviceMacAddr)
        {
            string text = ADBService.CreateMiInfo(device, true);

            if (!string.IsNullOrEmpty(device.WifiSSID))
            {
                WriteMiInfo(deviceId, text, "ssid", device.WifiSSID);
            }

            WriteMiInfo(deviceId, text, "android_id", device.AndroidId);
            WriteMiInfo(deviceId, text, "imei0", device.Imei);
            WriteMiInfo(deviceId, text, "imei1", device.Imei1);
            WriteMiInfo(deviceId, text, "meid", device.Imei != null && device.Imei.Length >= 13 ? device.Imei.Substring(0, 13) : device.Imei);
            WriteMiInfo(deviceId, text, "serial_number", device.SerialNo);
            WriteMiInfo(deviceId, text, "serialno_test", device.SerialNo, false);
            WriteMiInfo(deviceId, text, "description", device.BuildDescription);
            WriteMiInfo(deviceId, text, "bootloader", device.Bootloader);
            WriteMiInfo(deviceId, text, "bootloader_test", device.Bootloader, false);
            WriteMiInfo(deviceId, text, "model", device.Model);
            WriteMiInfo(deviceId, text, "model_test", device.Model, false);
            WriteMiInfo(deviceId, text, "manufacturer", device.Manufacturer);
            WriteMiInfo(deviceId, text, "brand", device.Manufacturer);
            WriteMiInfo(deviceId, text, "brand_test", device.Manufacturer, false);
            WriteMiInfo(deviceId, text, "hardware", device.Hardware);
            WriteMiInfo(deviceId, text, "hardware_test", device.Hardware, false);
            WriteMiInfo(deviceId, text, "baseband", device.Baseband);
            WriteMiInfo(deviceId, text, "platform", device.Platform);
            WriteMiInfo(deviceId, text, "incremental", device.BuildIncremental);
            WriteMiInfo(deviceId, text, "board", device.Board);
            WriteMiInfo(deviceId, text, "product", device.Product);
            WriteMiInfo(deviceId, text, "code", device.Code);
            WriteMiInfo(deviceId, text, "code_test", device.Code, false);
            WriteMiInfo(deviceId, text, "date", device.BuildDate);
            WriteMiInfo(deviceId, text, "date_utc", device.BuildDateUtc);
            WriteMiInfo(deviceId, text, "display_id", device.BuildDisplayId);
            WriteMiInfo(deviceId, text, "fingerprint", device.Fingerprint);
            WriteMiInfo(deviceId, text, "id", device.BuildId);
            WriteMiInfo(deviceId, text, "build_id", device.BuildId);
            WriteMiInfo(deviceId, text, "release", device.Release);
            WriteMiInfo(deviceId, text, "release_test", device.Release, false);
            WriteMiInfo(deviceId, text, "security_patch", device.SecurityPath);
            WriteMiInfo(deviceId, text, "security_patch_test", device.SecurityPath, false);
            WriteMiInfo(deviceId, text, "build_flavor", device.BuildFlavor);
            WriteMiInfo(deviceId, text, "build_host", device.BuildHost);
            WriteMiInfo(deviceId, text, "gl_vendor", device.GLVendor);
            WriteMiInfo(deviceId, text, "gl_renderer", device.GLRenderer);
            WriteMiInfo(deviceId, text, "sdk", device.SDK);
            WriteMiInfo(deviceId, text, "timezone", device.Timezone);

            bool flag2 = isFakeDeviceMacAddr && isFakeWifiMacAddr;
            if (flag2)
            {
                WriteMiInfo(deviceId, text, "mac_address", device.PhoneMacAddress);
            }

            if (isFakeWifiMacAddr)
            {
                WriteMiInfo(deviceId, text, "wifi_mac_address", device.WifiMacAddress);
                WriteMiInfo(deviceId, text, "bssid", device.BSSID);
            }

            bool flag3 = device.PhoneType == PhoneType.XiaoMiA1;
            if (flag3)
            {
                device.Latitude = "";
                device.Longitude = "";
            }

            bool flag4 = !string.IsNullOrEmpty(device.Latitude) && !string.IsNullOrEmpty(device.Longitude) && device.PhoneType != PhoneType.XiaoMiA1;
            if (flag4)
            {
                WriteMiInfo(deviceId, text, "latitude", device.Latitude);
                WriteMiInfo(deviceId, text, "longitude", device.Longitude);
            }

            WriteMiInfo(deviceId, text, "network_country", device.SimOperatorCountry);

            if (isFakeSIM)
            {
                WriteMiInfo(deviceId, text, "phone_number", device.SimPhoneNumber);
                WriteMiInfo(deviceId, text, "imsi", device.IMSI);
                WriteMiInfo(deviceId, text, "iccid", device.ICCID);
                WriteMiInfo(deviceId, text, "network_name", device.SimOperatorName);
                WriteMiInfo(deviceId, text, "network_numeric", device.SimOperatorNumeric);
            }
        }

        // Token: 0x06000042 RID: 66 RVA: 0x0000407E File Offset: 0x0000227E
        public static void RemoveLockScreenAndroid10Only(string deviceId)
        {
            ADBService.RemoveFile("/data/system/locksettings*", deviceId);
            ADBService.RemoveFile("/data/misc/keystore/user_0/*", deviceId);
        }

        // Token: 0x06000043 RID: 67 RVA: 0x0000409C File Offset: 0x0000229C
        public static bool IsSystemMounted(DeviceModel device)
        {
            bool result;
            switch (device.PhoneType)
            {
                case PhoneType.XiaoMiA1:
                    result = ADBService.isPathExists(device.DeviceId, "/system/system/etc");
                    break;
                case PhoneType.SamsungS7:
                case PhoneType.SamsungS9:
                case PhoneType.SamsungS9New:
                case PhoneType.XiaoMiA1New:
                    result = ADBService.isPathExists(device.DeviceId, "/system/etc");
                    break;
                case PhoneType.Pixel3a:
                case PhoneType.Pixel3aXL:
                case PhoneType.Pixel3:
                case PhoneType.Pixel3XL:
                case PhoneType.Pixel4:
                case PhoneType.Pixel4XL:
                    result = ADBService.isPathExists(device.DeviceId, "/system_root/system/etc");
                    break;
                default:
                    result = false;
                    break;
            }
            return result;
        }

        // Token: 0x06000044 RID: 68 RVA: 0x00004128 File Offset: 0x00002328
        public static void FakeLocationOnly(string deviceId, DeviceModel device, string lat, string lon)
        {
            string text = ADBService.CreateMiInfo(device, false);
            bool flag = !string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon);
            if (flag)
            {
                WriteMiInfo(deviceId, text, "latitude", lat);
                WriteMiInfo(deviceId, text, "longitude", lon);
            }
        }

        // Token: 0x06000045 RID: 69 RVA: 0x000041D0 File Offset: 0x000023D0
        public static void SetAdbRoot(string deviceSerial)
        {
            ADBService.RunCMDNoReturn("root", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("remount", deviceSerial, 5000);
        }

        // Token: 0x06000046 RID: 70 RVA: 0x000041F8 File Offset: 0x000023F8
        public static void pullOrPushFile(FileTransferAction action, string sourcePath, string destinationPath, string deviceSerial)
        {
            ADBService.CreateTempFolder(deviceSerial);
            ADBService.runCMD(string.Concat(new string[]
            {
                Enum.GetName(typeof(FileTransferAction), action).ToLower(),
                " \"",
                sourcePath,
                "\" \"",
                destinationPath,
                "\""
            }), deviceSerial);
        }

     
        public static bool CreateTempFolder(string deviceSerial)
        {
            bool result;
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, deviceSerial);
                bool flag = !Directory.Exists(path);
                if (flag)
                {
                    Directory.CreateDirectory(path);
                }
                result = true;
            }
            catch
            {
                result = false;
            }
            return result;
        }

 private static void DeleteTempFolder(string deviceSerial)
        {
            try
            {
                string path = Path.Combine(
                    AppContext.BaseDirectory,
                    deviceSerial
                );

                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch (Exception exception)
            {
                Console.WriteLine(
                    $"Delete temp folder failed: {exception.Message}"
                );
            }
        }
     

        private static bool ChangeBuildPropFile(
            string deviceSerial,
            string androidBuildPropPath,
            Dictionary<string, string> newValues
        )
        {
            string localBuildPropPath = Path.Combine(AppContext.BaseDirectory, deviceSerial, "build.prop");

            ADBService.pullOrPushFile(
                FileTransferAction.PULL,
                androidBuildPropPath,
                localBuildPropPath,
                deviceSerial
            );

            if (!File.Exists(localBuildPropPath))
            {
                return false;
            }

            List<string> lines = File.ReadAllLines(localBuildPropPath).ToList<string>();

            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];

                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#") || !line.Contains("="))
                {
                    continue;
                }

                string key = line.Split(new char[] { '=' })[0];

                if (newValues.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
                {
                    lines[i] = key + "=" + value;
                }
            }

            File.WriteAllLines(localBuildPropPath, lines.ToArray());

            ADBService.pullOrPushFile(
                FileTransferAction.PUSH,
                localBuildPropPath,
                androidBuildPropPath,
                deviceSerial
            );

            File.Delete(localBuildPropPath);

            return true;
        }

        public static bool ChangeDefaultBuildProp(string deviceSerial, DeviceModel deviceModel)
        {
            return ChangeBuildPropFile(
                deviceSerial,
                "default.prop",
                new Dictionary<string, string>
                {
                    ["ro.com.google.clientidbase"] = "android-" + deviceModel.Manufacturer
                }
            );
        }

        public static bool ChangeProductBuildProp(string deviceSerial, DeviceModel deviceModel)
        {
            return ChangeBuildPropFile(
                deviceSerial,
                "/product/build.prop",
                new Dictionary<string, string>
                {
                    ["ro.product.brand"] = deviceModel.Manufacturer,
                    ["ro.product.model"] = deviceModel.Model,
                    ["ro.boot.em.model"] = deviceModel.Model,
                    ["ro.product.manufacturer"] = deviceModel.Manufacturer,
                    ["ro.product.device"] = deviceModel.Code,
                    ["ro.product.name"] = deviceModel.Product,
                    ["ro.bootloader"] = deviceModel.Bootloader,
                    ["ro.boot.bootloader"] = deviceModel.Bootloader,
                    ["ro.baseband"] = deviceModel.Baseband,
                    ["ro.boot.hardware"] = deviceModel.Hardware,
                    ["ro.hardware"] = deviceModel.Hardware
                }
            );
        }

        public static bool ChangeODMBuildProp(string deviceSerial, DeviceModel deviceModel)
        {
            return ChangeBuildPropFile(
                deviceSerial,
                "/odm/etc/build.prop",
                new Dictionary<string, string>
                {
                    ["ro.odm.build.date"] = deviceModel.BuildDate,
                    ["ro.odm.build.date.utc"] = deviceModel.BuildDateUtc,
                    ["ro.odm.build.fingerprint"] = deviceModel.Fingerprint,
                    ["ro.odm.build.id"] = deviceModel.BuildId,
                    ["ro.odm.build.tags"] = "release-keys",
                    ["ro.odm.build.type"] = "user",
                    ["ro.odm.build.version.incremental"] = deviceModel.BuildIncremental,
                    ["ro.odm.build.version.release"] = deviceModel.Release,
                    ["ro.product.odm.brand"] = deviceModel.Manufacturer,
                    ["ro.product.odm.manufacturer"] = deviceModel.Manufacturer,
                    ["ro.product.odm.model"] = deviceModel.Model,
                    ["ro.product.odm.name"] = deviceModel.Product,
                    ["ro.product.odm.device"] = deviceModel.Code
                }
            );
        }

        public static bool ChangeSystemBuildProp(string deviceSerial, DeviceModel deviceModel)
        {
            return ChangeBuildPropFile(
                deviceSerial,
                "/system/build.prop",
                new Dictionary<string, string>
                {
                    ["ro.system.build.date"] = deviceModel.BuildDate,
                    ["ro.system.build.date.utc"] = deviceModel.BuildDateUtc,
                    ["ro.system.build.fingerprint"] = deviceModel.Fingerprint,
                    ["ro.build.fingerprint"] = deviceModel.Fingerprint,
                    ["ro.system.build.id"] = deviceModel.BuildId,
                    ["ro.system.build.tags"] = "release-keys",
                    ["ro.system.build.type"] = "user",
                    ["ro.system.build.version.incremental"] = deviceModel.BuildIncremental,
                    ["ro.system.build.version.release"] = deviceModel.Release,
                    ["ro.product.system.brand"] = deviceModel.Manufacturer,
                    ["ro.product.system.device"] = deviceModel.Code,
                    ["ro.product.system.manufacturer"] = deviceModel.Manufacturer,
                    ["ro.product.system.model"] = deviceModel.Model,
                    ["ro.product.system.name"] = deviceModel.Product,
                    ["ro.build.id"] = deviceModel.BuildId,
                    ["ro.build.display.id"] = deviceModel.BuildDisplayId,
                    ["ro.build.version.incremental"] = deviceModel.BuildIncremental,
                    ["ro.build.version.release"] = deviceModel.Release,
                    ["ro.build.version.security_patch"] = deviceModel.SecurityPath,
                    ["ro.build.date"] = deviceModel.BuildDate,
                    ["ro.build.date.utc"] = deviceModel.BuildDateUtc,
                    ["ro.build.type"] = "user",
                    ["ro.build.user"] = "user",
                    ["ro.build.host"] = deviceModel.BuildHost,
                    ["ro.build.tags"] = "release-keys",
                    ["ro.build.flavor"] = deviceModel.BuildFlavor,
                    ["ro.build.product"] = deviceModel.Code,
                    ["ro.lineage.device"] = deviceModel.Code
                }
            );
        }

        public static bool ChangeVendorBuildProp(string deviceSerial, DeviceModel deviceModel)
        {
            return ChangeBuildPropFile(
                deviceSerial,
                "/vendor/build.prop",
                new Dictionary<string, string>
                {
                    ["ro.vendor.build.security_patch"] = deviceModel.SecurityPath,
                    ["ro.product.board"] = deviceModel.Board,
                    ["ro.board.platform"] = deviceModel.Platform,
                    ["ro.vendor.build.date"] = deviceModel.BuildDate,
                    ["ro.vendor.build.date.utc"] = deviceModel.BuildDateUtc,
                    ["ro.vendor.build.fingerprint"] = deviceModel.Fingerprint,
                    ["ro.vendor.build.id"] = deviceModel.BuildId,
                    ["ro.vendor.build.tags"] = "release-keys",
                    ["ro.vendor.build.type"] = "user",
                    ["ro.vendor.build.version.incremental"] = deviceModel.BuildIncremental,
                    ["ro.vendor.build.version.release"] = deviceModel.Release,
                    ["ro.product.vendor.brand"] = deviceModel.Manufacturer,
                    ["ro.product.vendor.manufacturer"] = deviceModel.Manufacturer,
                    ["ro.product.vendor.model"] = deviceModel.Model,
                    ["ro.product.vendor.name"] = deviceModel.Product,
                    ["ro.product.vendor.device"] = deviceModel.Code,
                    ["ro.bootimage.build.date"] = deviceModel.BuildDate,
                    ["ro.bootimage.build.date.utc"] = deviceModel.BuildDateUtc,
                    ["ro.bootimage.build.fingerprint"] = deviceModel.Fingerprint
                }
            );
        }


        private static bool ReplaceBuildPropInTWRPFile(string deviceSerial, string androidBuildPropPath, Dictionary<string, string> buildInfo)
        {
            string localBuildPropPath = Path.Combine(AppContext.BaseDirectory, deviceSerial, "build.prop");

            ADBService.pullOrPushFile(FileTransferAction.PULL, androidBuildPropPath, localBuildPropPath, deviceSerial);

            if (!File.Exists(localBuildPropPath))
            {
                return false;
            }

            List<string> props = File.ReadAllLines(localBuildPropPath).ToList<string>();

            for (int i = 0; i < props.Count; i++)
            {
                string currentLine = props[i];

                if (string.IsNullOrEmpty(currentLine) || currentLine.StartsWith("#") || !currentLine.Contains("="))
                {
                    continue;
                }

                string propKey = currentLine.Split(new char[]
                {
            '='
                })[0];

                KeyValuePair<string, string> keyValuePair = buildInfo.FirstOrDefault(
                    (KeyValuePair<string, string> x) => x.Key.Equals(propKey)
                );

                if (!string.IsNullOrEmpty(keyValuePair.Key) && !string.IsNullOrEmpty(keyValuePair.Value))
                {
                    props[i] = keyValuePair.Key + "=" + keyValuePair.Value;
                }
            }

            if (props.Count == 0 || props.Last<string>() != "")
            {
                props.Add("");
            }

            File.WriteAllLines(localBuildPropPath, props.ToArray());

            Thread.Sleep(100);
            ADBService.pullOrPushFile(FileTransferAction.PUSH, localBuildPropPath, androidBuildPropPath, deviceSerial);
            Thread.Sleep(100);

            File.Delete(localBuildPropPath);

            return true;
        }

        private static bool ReplaceBuildPropInTWRPFileStrict(string deviceSerial, string androidBuildPropPath, Dictionary<string, string> buildInfo)
        {
            string localBuildPropPath = Path.Combine(AppContext.BaseDirectory, deviceSerial, "build.prop");

            ADBService.pullOrPushFile(
                FileTransferAction.PULL,
                androidBuildPropPath,
                localBuildPropPath,
                deviceSerial
            );

            if (!File.Exists(localBuildPropPath))
            {
                return false;
            }

            List<string> props = File.ReadAllLines(localBuildPropPath).ToList<string>();

            for (int i = 0; i < props.Count; i++)
            {
                string currentLine = props[i];

                if (string.IsNullOrEmpty(currentLine) || currentLine.StartsWith("#") || !currentLine.Contains("="))
                {
                    continue;
                }

                string propKey = currentLine.Split(new char[]
                {
            '='
                })[0];

                KeyValuePair<string, string> keyValuePair = buildInfo.FirstOrDefault(
                    (KeyValuePair<string, string> x) => x.Key.Equals(propKey)
                );

                string value = keyValuePair.Key + "=";

                if (!string.IsNullOrEmpty(keyValuePair.Key) && !string.IsNullOrEmpty(keyValuePair.Value))
                {
                    if (props[i].Contains(value))
                    {
                        props[i] = keyValuePair.Key + "=" + keyValuePair.Value;
                    }
                    else
                    {
                        Console.WriteLine("No key for replace...");
                    }
                }
            }

            if (props.Count == 0 || props.Last<string>() != "")
            {
                props.Add("");
            }

            File.WriteAllLines(localBuildPropPath, props.ToArray());

            Thread.Sleep(100);
            ADBService.pullOrPushFile(FileTransferAction.PUSH, localBuildPropPath, androidBuildPropPath, deviceSerial);
            Thread.Sleep(100);

            File.Delete(localBuildPropPath);

            return true;
        }

        public static bool ChangeDefaultBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ADBService.ReplaceBuildPropInTWRPFile(deviceSerial, "default.prop", buildInfo);
        }

        public static bool ChangeProductBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ADBService.ReplaceBuildPropInTWRPFile(deviceSerial, "/system/product/build.prop", buildInfo);
        }

        public static bool ChangeODMBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ADBService.ReplaceBuildPropInTWRPFile(deviceSerial, "/vendor/odm/etc/build.prop", buildInfo);
        }

        public static bool ChangeSystemBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ADBService.ReplaceBuildPropInTWRPFile(deviceSerial, "/system/build.prop", buildInfo);
        }

        public static bool ChangeVendorBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ADBService.ReplaceBuildPropInTWRPFile(deviceSerial, "/vendor/build.prop", buildInfo);
        }

        public static bool ChangeBuildPropInTWRP(string deviceSerial, string buildPropPath, Dictionary<string, string> buildInfo)
        {
            return ADBService.ReplaceBuildPropInTWRPFileStrict(deviceSerial, buildPropPath, buildInfo);
        }


        private static void ReplaceBuildProp(string androidFilePath, Dictionary<string, string> newSettingValues, string deviceId)
        {
            string text = ADBService.runCMD("shell cat " + androidFilePath, deviceId);
            foreach (KeyValuePair<string, string> keyValuePair in newSettingValues)
            {
                int num = text.IndexOf(keyValuePair.Key);
                bool flag = keyValuePair.Key == "ro.build.product";
                if (flag)
                {
                    num = text.LastIndexOf(keyValuePair.Key);
                }
                bool flag2 = num >= 0;
                if (flag2)
                {
                    string text2 = text.Substring(num, text.IndexOf('\n', num) - num - 1);
                    bool flag3 = text2.Contains(keyValuePair.Key + "=");
                    if (flag3)
                    {
                        ADBService.RunCMDNoReturn(string.Format("shell \"sed -i 's|{0}|{1}|g' {2}\" ", text2, (keyValuePair.Key + "=" + keyValuePair.Value).Replace("/", "\\/"), androidFilePath), deviceId, 5000);
                    }
                    else
                    {
                        Console.WriteLine("No key for replace...");
                    }
                }
            }
        }

        // Token: 0x06000054 RID: 84 RVA: 0x000057FC File Offset: 0x000039FC
        private static void RemoveBuildProp(string androidFilePath, List<string> keys, string deviceId)
        {
            string text = ADBService.runCMD("shell cat " + androidFilePath, deviceId);
            foreach (string text2 in keys)
            {
                int num = text.IndexOf(text2);
                bool flag = num >= 0;
                if (flag)
                {
                    string text3 = text.Substring(num, text.IndexOf('\n', num) - num - 1);
                    bool flag2 = text3.Contains(text2 + "=");
                    if (flag2)
                    {
                        ADBService.RunCMDNoReturn(string.Format("shell \"sed -i 's|{0}|{1}|g' {2}\" ", text3, string.Format("#Removed_By_MiChangerPlus", text2), androidFilePath), deviceId, 5000);
                    }
                    else
                    {
                        Console.WriteLine("No key for replace...");
                    }
                }
            }
        }

        // Token: 0x06000055 RID: 85 RVA: 0x000058DC File Offset: 0x00003ADC
        public static void clearSystemStats(string deviceId)
        {
            RemovePaths(deviceId, SystemStatsPaths);
        }

        // Token: 0x06000056 RID: 86 RVA: 0x00005950 File Offset: 0x00003B50
        public static void resetFactoryInTWRP(string deviceId, int version)
        {
            ADBService.RunCMDNoReturn("shell twrp wipe cache", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp wipe dalvik", deviceId, 5000);

            RemovePaths(deviceId, SystemStatsPaths);
            RemovePaths(deviceId, SystemCleanPaths);

            List<string> allFromPath = ADBService.getAllFromPath(deviceId, "/data");
            bool flag = allFromPath.Count <= 0;
            if (!flag)
            {
                allFromPath.Remove("misc");
                allFromPath.Remove("property");
                allFromPath.Remove("system");
                allFromPath.Remove("unencrypted");
                bool flag2 = allFromPath.Count <= 0;
                if (!flag2)
                {
                    bool flag3 = version == 11;
                    if (flag3)
                    {
                        ADBService.RunCMDNoReturn("shell \"find /data/data/*/* | grep -v 'spblob' | xargs rm -rf\"", deviceId, 5000);
                        allFromPath.Remove("data");
                    }
                    foreach (string str in allFromPath)
                    {
                        ADBService.RemoveFile("/data/" + str, deviceId);
                    }
                }
            }
        }

        // Token: 0x06000057 RID: 87 RVA: 0x00005BF8 File Offset: 0x00003DF8
        public static void cleanGMSPackagesAndAccounts(string deviceSerial, int version, string packgesXmlPath = "", bool deleteUserApp = true)
        {
            foreach (string str in new List<string>
            {
                "com.android.vending",
                "com.google.android.gms",
                "com.android.chrome",
                "tugapower.codeaurora.browser",
                "com.google.android.gm",
                "com.google.android.gsf",
                "com.google.android.gsf.login",
                "com.google.android.ext.services",
                "com.google.android.onetimeinitializer",
                "com.google.android.ext.shared",
                "com.android.webview",
                "com.google.android.webview",
                "org.lineageos.jelly",
                "com.android.htmlviewer",
                "com.google.android.gms.location.history",
                "com.google.android.syncadapters.contacts",
                "com.google.android.ims",
                "com.google.android.play.games",
                "com.google.android.backuptransport"
            })
            {
                bool flag = version == 11;
                if (flag)
                {
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user_de/0/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user/0/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "/*\"", deviceSerial, 5000);
                }
                else
                {
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user_de/0/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user/0/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "/\"", deviceSerial, 5000);
                }
            }
            if (deleteUserApp)
            {
                ADBService.deleteDataUserApp(deviceSerial, "com.android.vending", version);
                ADBService.deleteDataUserApp(deviceSerial, "com.google.android.gms", version);
                ADBService.deleteDataUserApp(deviceSerial, "com.google.android.ims", version);
            }
            ADBService.deleteDataUserApp(deviceSerial, "com.google.android.webview", version);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/graphicsstats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/dropbox/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/netstats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/procstats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/usagestats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/syncmanager-log/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/log-files.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/last-header.txt", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/last-fstrim", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/entropy.dat", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/appops.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/cachequota.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/device_policies.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/diskstats_cache.json", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/job", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/notification_log*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/profiles.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/recoverablekeystore*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/slice", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/sync", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/watchlist*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/uiderrors.txt", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/users/0/registered_services", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/misc/keystore/user_0/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/local/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/drm", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/anr", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/package_cache", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_ce/0/launch_params/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/backup", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_ce/0/accounts*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_ce/0/recent*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_de/0/accounts*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_de/0/snapshots*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/users/0/settings_ssaid.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/tombstones", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_de/0/persisted_taskIds.txt", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell \"find /data/system_de/0/* | grep -v 'spblob' | xargs rm -rf\"", deviceSerial, 5000);
            bool flag2 = string.IsNullOrEmpty(packgesXmlPath);
            if (!flag2)
            {
                try
                {
                    bool flag3 = !Directory.Exists(packgesXmlPath);
                    if (flag3)
                    {
                        Directory.CreateDirectory(packgesXmlPath);
                    }
                    string text = "/data/system/packages.xml";
                    string text2 = packgesXmlPath + "\\packages.xml";
                    ADBService.pullOrPushFile(FileTransferAction.PULL, text, text2, deviceSerial);
                    XmlService.editDateTimeInstallGooglePackages(text2, new string[]
                    {
                        "com.google.android.gms",
                        "com.android.vending"
                    });
                    ADBService.pullOrPushFile(FileTransferAction.PUSH, text2, text, deviceSerial);
                    ADBService.updateDateTimeModification("priv-app", "Phonesky", deviceSerial);
                    ADBService.updateDateTimeModification("priv-app", "PrebuiltGmsCorePi", deviceSerial);
                    ADBService.updateDateTimeModification("priv-app", "GoogleServicesFramework", deviceSerial);
                    File.Delete(text2);
                }
                catch
                {
                }
            }
        }

        // Token: 0x06000058 RID: 88 RVA: 0x00006270 File Offset: 0x00004470
        public static List<string> getAllFromPath(string deviceId, string path)
        {
            List<string> list = new List<string>();
            try
            {
                list.AddRange(ADBService.runCMD("shell ls " + path, deviceId).Replace("\r", string.Empty).Split(new char[]
                {
                    '\n'
                }).ToList<string>());
                list.Remove(string.Empty);
            }
            catch
            {
                list = new List<string>();
            }
            return list;
        }

        // Token: 0x06000059 RID: 89 RVA: 0x000062F0 File Offset: 0x000044F0
        public static void cleanSystemData(string deviceSerial, int version, string packgesXmlPath = "", bool deleteUserApp = true)
        {
            foreach (string str in new List<string>
            {
                "com.android.vending",
                "com.google.android.gms",
                "com.android.chrome",
                "tugapower.codeaurora.browser",
                "com.google.android.gm",
                "com.google.android.gsf",
                "com.google.android.gsf.login",
                "com.google.android.ext.services",
                "com.google.android.onetimeinitializer",
                "com.google.android.ext.shared",
                "com.android.webview",
                "com.google.android.webview",
                "org.lineageos.jelly",
                "com.android.htmlviewer",
                "com.google.android.gms.location.history",
                "com.google.android.syncadapters.contacts",
                "com.google.android.ims",
                "com.google.android.play.games",
                "com.google.android.backuptransport"
            })
            {
                bool flag = version == 11;
                if (flag)
                {
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user_de/0/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user/0/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + str + "/*\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "/*\"", deviceSerial, 5000);
                }
                else
                {
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user_de/0/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/user/0/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + str + "\"", deviceSerial, 5000);
                    ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + str + "\"", deviceSerial, 5000);
                }
            }
            if (deleteUserApp)
            {
                ADBService.deleteDataUserApp(deviceSerial, "com.android.vending", version);
                ADBService.deleteDataUserApp(deviceSerial, "com.google.android.gms", version);
                ADBService.deleteDataUserApp(deviceSerial, "com.google.android.ims", version);
            }
            ADBService.deleteDataUserApp(deviceSerial, "com.google.android.webview", version);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/graphicsstats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/dropbox/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/netstats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/procstats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/usagestats/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/syncmanager-log/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/log-files.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/last-header.txt", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/last-fstrim", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/entropy.dat", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/appops.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/cachequota.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/device_policies.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/diskstats_cache.json", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/job", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/notification_log*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/profiles.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/recoverablekeystore*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/slice", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/sync", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/package_cache", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/watchlist*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/uiderrors.txt", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/users/0/registered_services", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/misc/keystore/user_0/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/local/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/drm", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/anr", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_ce/0/launch_params/*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/backup", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_ce/0/recent*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_de/0/snapshots*", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system/users/0/settings_ssaid.xml", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/tombstones", deviceSerial, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/system_de/0/persisted_taskIds.txt", deviceSerial, 5000);
            bool flag2 = string.IsNullOrEmpty(packgesXmlPath);
            if (!flag2)
            {
                try
                {
                    bool flag3 = !Directory.Exists(packgesXmlPath);
                    if (flag3)
                    {
                        Directory.CreateDirectory(packgesXmlPath);
                    }
                    string text = "/data/system/packages.xml";
                    string text2 = packgesXmlPath + "\\packages.xml";
                    ADBService.pullOrPushFile(FileTransferAction.PULL, text, text2, deviceSerial);
                    XmlService.editDateTimeInstallGooglePackages(text2, new string[]
                    {
                        "com.google.android.gms",
                        "com.android.vending"
                    });
                    ADBService.pullOrPushFile(FileTransferAction.PUSH, text2, text, deviceSerial);
                    ADBService.updateDateTimeModification("priv-app", "Phonesky", deviceSerial);
                    ADBService.updateDateTimeModification("priv-app", "PrebuiltGmsCorePi", deviceSerial);
                    ADBService.updateDateTimeModification("priv-app", "GoogleServicesFramework", deviceSerial);
                    File.Delete(text2);
                }
                catch
                {
                }
            }
        }

        // Token: 0x0600005A RID: 90 RVA: 0x00006934 File Offset: 0x00004B34
        public static void deleteDataUserApp(string deviceSerial, string package, int version)
        {
            string userAppPath = ADBService.GetUserAppPath(deviceSerial, package, version);
            bool flag = !string.IsNullOrEmpty(userAppPath);
            if (flag)
            {
                ADBService.RunCMDNoReturn("shell rm -rf " + userAppPath, deviceSerial, 5000);
            }
        }

        // Token: 0x0600005B RID: 91 RVA: 0x00006974 File Offset: 0x00004B74
        public static string GetUserAppPath(string deviceSerial, string package, int version)
        {
            bool flag = version <= 10;
            if (flag)
            {
                string text = (from s in ADBService.runCMD("shell ls /data/app/", deviceSerial).Split(new char[]
                {
                    '\n'
                }).ToList<string>()
                               where !string.IsNullOrWhiteSpace(s)
                               select s).Distinct<string>().ToList<string>().FirstOrDefault((string x) => x.Contains(package));
                bool flag2 = !string.IsNullOrEmpty(text);
                if (flag2)
                {
                    string text2 = "/data/app/" + text.Replace("\r", string.Empty).Replace("\n", string.Empty);
                    bool flag3 = version == 10;
                    if (flag3)
                    {
                        return text2 + "/*";
                    }
                    return text2;
                }
            }
            bool flag4 = version >= 11;
            if (flag4)
            {
                string text3 = (from s in ADBService.runCMD("shell ls /data/app/*", deviceSerial).Replace(":\r\n", ":").Replace("\r", string.Empty).Split(new char[]
                {
                    '\n'
                }).ToList<string>()
                                where !string.IsNullOrWhiteSpace(s)
                                select s).Distinct<string>().ToList<string>().FirstOrDefault((string x) => x.Contains(package));
                bool flag5 = !string.IsNullOrEmpty(text3);
                if (flag5)
                {
                    return text3.Replace(":", "/") + "/*";
                }
            }
            return string.Empty;
        }

        // Token: 0x0600005C RID: 92 RVA: 0x00006B30 File Offset: 0x00004D30
        public static void cleanGoogleAppWhenRestore(string deviceSerial)
        {
            foreach (string str in new List<string>
            {
                "com.google.android.gm",
                "com.android.chrome",
                "com.google.android.youtube"
            })
            {
                ADBService.RunCMDNoReturn("shell rm -rf /data/data/" + str, deviceSerial, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /data/user_de/0/" + str, deviceSerial, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /data/user/0/" + str, deviceSerial, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/Android/data/" + str, deviceSerial, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /data/misc/profiles/ref/" + str, deviceSerial, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /data/misc/profiles/cur/0/" + str, deviceSerial, 5000);
            }
        }

        // Token: 0x0600005D RID: 93 RVA: 0x00006C34 File Offset: 0x00004E34
        public static void ForceStopPackage(string package, string deviceIP)
        {
            ADBService.RunCMDNoReturn("shell \"am force-stop " + package + "\"", deviceIP, 5000);
        }

        // Token: 0x0600005E RID: 94 RVA: 0x00006C53 File Offset: 0x00004E53
        public static void moveFile(string source, string destination, string deviceIP)
        {
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"mv ",
                source,
                " ",
                destination,
                "\""
            }), deviceIP, 5000);
        }

        // Token: 0x0600005F RID: 95 RVA: 0x00006C90 File Offset: 0x00004E90
        public static void WipePackage(string packageName, string deviceId)
        {
            bool flag = !string.IsNullOrEmpty(packageName);
            if (flag)
            {
                ADBService.RunCMDNoReturn("shell pm clear " + packageName, deviceId, 5000);
            }
        }

        // Token: 0x06000060 RID: 96 RVA: 0x00006CC4 File Offset: 0x00004EC4
        public static void updateDateTimeModification(string package, string deviceId)
        {
            ADBService.RunCMDNoReturn("shell \"find ./data/app/" + package + "* -exec touch -m -a {} +\"", deviceId, 5000);
        }

        // Token: 0x06000061 RID: 97 RVA: 0x00006CE3 File Offset: 0x00004EE3
        public static void updateDateTimeModification(string prefix, string appName, string deviceSerial)
        {
            ADBService.RunCMDNoReturn(string.Format("shell \"find ./system/{1}/{0} -exec touch -m -a {{}} +\"", appName, prefix), deviceSerial, 5000);
            ADBService.RunCMDNoReturn(string.Format("shell \"find ./system/{1}/{0}/{0}.apk -exec touch -m -a {{}} +\"", appName, prefix), deviceSerial, 5000);
        }

        // Token: 0x06000062 RID: 98 RVA: 0x00006D16 File Offset: 0x00004F16
        public static void updateFileDateTimeModification(string filePath, string deviceId)
        {
            ADBService.RunCMDNoReturn("shell \"find " + filePath + " -exec touch -m -a {} +\"", deviceId, 5000);
        }

        // Token: 0x06000063 RID: 99 RVA: 0x00006D38 File Offset: 0x00004F38
        public static void putSetting(string key, string value, string deviceId, string settingType = "global")
        {
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell settings put ",
                settingType,
                " ",
                key,
                " '",
                value,
                "'"
            }), deviceId, 5000);
        }

        // Token: 0x06000064 RID: 100 RVA: 0x00006D8C File Offset: 0x00004F8C
        public static void WipePackagesBeforeChangeInfo(string[] list3rdPackages, string deviceId, bool isNotClearCHPlay = false)
        {
            string[] first = new string[0];
            bool flag = !isNotClearCHPlay;
            if (flag)
            {
                first = first.Concat(new string[]
                {
                    "com.android.vending",
                    "com.google.android.gms",
                    "com.android.chrome",
                    "tugapower.codeaurora.browser",
                    "com.google.android.gm",
                    "com.google.android.gsf",
                    "com.google.android.gsf.login",
                    "com.google.android.ext.services",
                    "com.google.android.onetimeinitializer",
                    "com.google.android.ext.shared",
                    "com.android.webview",
                    "com.google.android.webview",
                    "org.lineageos.jelly",
                    "com.android.htmlviewer",
                    "com.google.android.gms.location.history",
                    "com.google.android.syncadapters.contacts",
                    "com.google.android.ims",
                    "com.google.android.play.games",
                    "com.google.android.backuptransport"
                }).ToArray<string>();
            }
            string[] array = first.Concat(list3rdPackages).ToArray<string>();
            foreach (string text in array)
            {
                bool flag2 = !string.IsNullOrEmpty(text);
                if (flag2)
                {
                    ADBService.ClearPackage(text, deviceId);
                }
            }
        }

        // Token: 0x06000065 RID: 101 RVA: 0x00006EA8 File Offset: 0x000050A8
        public static void WipePackagesInTWRPAfterChangeInfo(string[] list3rdPackages, string deviceId)
        {
            foreach (string text in list3rdPackages)
            {
                bool flag = !string.IsNullOrEmpty(text);
                if (flag)
                {
                    ADBService.RunCMDNoReturn("shell rm -rf /data/data/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /data/user_de/0/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /sdcard/Android/data/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /data/misc/profiles/ref/0/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /data/misc/profiles/ref/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /data/misc/profiles/cur/0/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /data/misc/profiles/cur/" + text, deviceId, 5000);
                    ADBService.RunCMDNoReturn("shell rm -rf /sdcard/Android/data/" + text, deviceId, 5000);
                }
            }
        }

        // Token: 0x06000066 RID: 102 RVA: 0x00006FA0 File Offset: 0x000051A0
        public static void wipePackagesChanger(string[] packages, string deviceId)
        {
            string sourcePath = "/data/system/packages.xml";
            Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, deviceId));
            string text = Path.Combine(AppContext.BaseDirectory, deviceId, "packages.xml");
            ADBService.pullOrPushFile(FileTransferAction.PULL, sourcePath, Path.Combine(AppContext.BaseDirectory, deviceId), deviceId);
            packages = packages.Concat(new string[]
            {
                "com.google.android.gms",
                "com.android.vending"
            }).ToArray<string>();
            string[] array = packages;
            foreach (string text2 in array)
            {
                string text3 = RandomService.generateBase64String();
                string destination = string.Concat(new string[]
                {
                    "/data/app/",
                    text2,
                    "-",
                    text3,
                    "/"
                });
                string text4 = XmlService.editPackagesInfo(text, text3, "", new string[]
                {
                    text2
                });
                bool flag = !string.IsNullOrEmpty(text4);
                if (flag)
                {
                    ADBService.moveFile(text4, destination, deviceId);
                }
                ADBService.updateDateTimeModification(text2, deviceId);
            }
            ADBService.pullOrPushFile(FileTransferAction.PUSH, text, "/data/system/", deviceId);
            ADBService.updateFileDateTimeModification("./etc/security/otacerts.zip", deviceId);
            ADBService.putSetting(Constants.GlobalAndroidSettings.ANDROID_ID, RandomService.getRandomStringHex16Digit(), deviceId, "global");
            File.Delete(text);
            Directory.Delete(Path.Combine(AppContext.BaseDirectory, deviceId), true);
        }

        // Token: 0x06000067 RID: 103 RVA: 0x000070F1 File Offset: 0x000052F1
        public static void restartDevice(string deviceId)
        {
            ADBService.RunCMDNoReturn("reboot", deviceId, 5000);
        }

        // Token: 0x06000068 RID: 104 RVA: 0x00007108 File Offset: 0x00005308
        public static void ChangeToRecoveryMode(string deviceId)
        {
            ADBService.RunCMDNoReturn("reboot recovery", deviceId, 5000);
            ADBService.RunCMDNoReturn("wait-for-recovery", deviceId, 90000);
            string twrpversion = ADBService.getTWRPVersion(deviceId);
            while (string.IsNullOrEmpty(twrpversion))
            {
                Thread.Sleep(1000);
                twrpversion = ADBService.getTWRPVersion(deviceId);
            }
        }

        // Token: 0x06000069 RID: 105 RVA: 0x00007160 File Offset: 0x00005360
        public static void MountFolderBeforeChange(string deviceId, bool remountrw = true)
        {
            ADBService.RunCMDNoReturn("shell twrp mount /system", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /system_ext", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /vendor", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /product", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /odm", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /persist", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /firmware", deviceId, 5000);
            if (remountrw)
            {
                ADBService.RunCMDNoReturn("shell twrp remountrw /system", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell twrp remountrw /vendor", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell twrp remountrw /odm", deviceId, 5000);
            }
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/system_root\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/system_ext\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/vendor\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/product\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/odm\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/persist\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/firmware\"", deviceId, 5000);
        }

        // Token: 0x0600006A RID: 106 RVA: 0x00007298 File Offset: 0x00005498
        public static void MountFolderBeforeChangeS9(string deviceId)
        {
            ADBService.RunCMDNoReturn("shell twrp mount /system", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /vendor", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp mount /odm", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp remountrw /system", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp remountrw /vendor", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell twrp remountrw /odm", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/system_root\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/vendor\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/odm\"", deviceId, 5000);
        }

        // Token: 0x0600006B RID: 107 RVA: 0x00007340 File Offset: 0x00005540
        private static uint IsPixelDevice(DeviceModel device)
        {
            bool flag = device.PhoneType - PhoneType.Pixel3a <= 5;
            uint result;
            if (flag)
            {
                result = 1U;
            }
            else
            {
                result = 0U;
            }
            return result;
        }

        public static bool SaveS9DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(16).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp10 buildProp = new BuildProp10(deviceModel);
                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                string[] array = new string[]
                {
                    "default.prop",
                    "/system/product/build.prop",
                    "/vendor/odm/etc/build.prop",
                    "/system/build.prop",
                    "/vendor/build.prop"
                };
                foreach (string text in array)
                {
                    ADBService.ChangeBuildPropInTWRP(deviceId, text, buildProp.info);
                    ADBService.RemoveBuildProp(text, removeBuildProp.info, deviceId);
                    ADBService.resetSEContext(text, deviceId);
                }
                ADBService.SetS9DeviceMAC(deviceId, isFakeWifiMacAddr && isFakeDeviceMacAddr);
                ADBService.RemoveLockScreenAndroid10Only(deviceId);
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool SaveA1Android10DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(16).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp10A1 buildProp10A = new BuildProp10A1(deviceModel);
                string[] array = new string[]
                {
                    "/default.prop",
                    "/prop.default",
                    "/system/product/build.prop",
                    "/system/vendor/odm/etc/build.prop",
                    "/system/build.prop",
                    "/system/vendor/build.prop"
                };
                foreach (string text in array)
                {
                    ADBService.ChangeBuildPropInTWRP(deviceId, text, buildProp10A.info);
                    ADBService.resetSEContext(text, deviceId);
                }
                ADBService.SetS9DeviceMAC(deviceId, isFakeDeviceMacAddr && isFakeWifiMacAddr);
                if (isFakeWifiMacAddr)
                {
                    ADBService.FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                }
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                ADBService.RemoveLockScreenAndroid10Only(deviceId);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool SaveS7Android10DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(16).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp11S7 buildProp11S = new BuildProp11S7(deviceModel);
                string[] array = new string[]
                {
                    "default.prop",
                    "/system/product/build.prop",
                    "/system/vendor/odm/etc/build.prop",
                    "/system/build.prop",
                    "/system/system_ext/build.prop",
                    "/system/vendor/build.prop"
                };
                foreach (string text in array)
                {
                    ADBService.ChangeBuildPropInTWRP(deviceId, text, buildProp11S.info);
                    ADBService.resetSEContext(text, deviceId);
                }
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool SaveS9NewAndroid12DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false, bool isChangeTimezone = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(16).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp12 buildProp = new BuildProp12(deviceModel);
                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                string[] array = new string[]
                {
                    "default.prop",
                    "/odm/build.prop",
                    "/odm/etc/build.prop",
                    "/system/build.prop",
                    "/system/product/etc/build.prop",
                    "/system/system_ext/etc/build.prop",
                    "/vendor/build.prop",
                    "/vendor/vendor_dlkm/etc/build.prop",
                    "/vendor/odm/etc/build.prop"
                };
                foreach (string text in array)
                {
                    ADBService.ChangeBuildPropInTWRP(deviceId, text, buildProp.info);
                    ADBService.RemoveBuildProp(text, removeBuildProp.info, deviceId);
                    ADBService.resetSEContext(text, deviceId);
                }
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (isChangeTimezone && !string.IsNullOrEmpty(deviceModel.Timezone))
                {
                    ADBService.ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                  
                }
                //ADBService.ChangeLocaleInTWRP(deviceId, "vi-VN");
                ADBService.RemoveLockScreenAndroid10Only(deviceId);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static void FixPersistentProp(string deviceId)
        {
            ADBService.pullOrPushFile(FileTransferAction.PUSH, Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Resources\\settings"), "/data/property/persistent_properties", deviceId);
            ADBService.RunCMDNoReturn("shell chmod 600 /data/property/persistent_properties", deviceId, 5000);
        }

        public static void ChangeTimezoneInTWRP(string deviceId, string newTimezone)
        {
            string input = (from x in ADBService.runCMD("shell cat /data/property/persistent_properties", deviceId).Split(new char[]
            {
                '\n'
            }).ToList<string>()
                            where x.Contains("persist.sys.timezone")
                            select x).FirstOrDefault<string>().Replace("persist.sys.timezone", string.Empty);
            ADBService.RunCMDNoReturn(string.Format("shell \"sed -i 's|{0}|{1}|g' {2}\" ", new Regex("[^a-zA-Z0-9/_]").Replace(input, ""), newTimezone, "/data/property/persistent_properties"), deviceId, 5000);
            ADBService.runCMD("shell cat /data/property/persistent_properties", deviceId);
            ADBService.RunCMDNoReturn("shell chmod 600 /data/property/persistent_properties", deviceId, 5000);
        }
        public static void ChangeLocaleInTWRP(string deviceId, string locale)
        {
            string filePath = "/data/property/persistent_properties";

            string input = (from x in ADBService.runCMD("shell cat " + filePath, deviceId).Split(new char[]
            {
        '\n'
            }).ToList<string>()
                            where x.Contains("persist.sys.locale")
                            select x).FirstOrDefault<string>();

            if (string.IsNullOrEmpty(input))
            {
                ADBService.RunCMDNoReturn(
                    string.Format("shell \"echo 'persist.sys.locale={0}' >> {1}\" ", locale, filePath),
                    deviceId,
                    5000
                );
            }
            else
            {
                ADBService.RunCMDNoReturn(
                    string.Format(
                        "shell \"sed -i 's|{0}|persist.sys.locale={1}|g' {2}\" ",
                        new Regex("[^a-zA-Z0-9/_=.:+-]").Replace(input.Trim(), ""),
                        locale,
                        filePath
                    ),
                    deviceId,
                    5000
                );
            }

            ADBService.runCMD("shell cat " + filePath, deviceId);
            ADBService.RunCMDNoReturn("shell chmod 600 " + filePath, deviceId, 5000);
        }

        public static void SetS9DeviceMAC(string deviceId, bool isFakeDeviceMac)
        {
            string text = "/data/misc/wifi/WifiConfigStore.xml";
            string text2 = ADBService.runCMD("shell cat /data/misc/wifi/WifiConfigStore.xml", deviceId);
            string value = string.Format("\"MacRandomizationSetting\" value=\"{0}\"", isFakeDeviceMac ? 1 : 0);
            string text3 = string.Format("\\\"MacRandomizationSetting\\\" value=\\\"{0}\\\"", isFakeDeviceMac ? 1 : 0);
            string text4 = string.Format("\\\"MacRandomizationSetting\\\" value=\\\"{0}\\\"", (!isFakeDeviceMac) ? 1 : 0);
            int num = text2.IndexOf(value);
            int num2 = 10;
            while (num > 0 && num2-- > 0)
            {
                ADBService.RunCMDNoReturn(string.Concat(new string[]
                {
                    "shell \"sed -i 's|",
                    text3,
                    "|",
                    text4,
                    "|g' ",
                    text,
                    "\" "
                }), deviceId, 5000);
                num = ADBService.runCMD("shell cat /data/misc/wifi/WifiConfigStore.xml", deviceId).IndexOf(value);
            }
            ADBService.resetSEContext(text, deviceId);
        }

        public static bool SavePixelDeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(16).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp11 buildProp = new BuildProp11(deviceModel);
                string[] array = new string[]
                {
                    "/system_root/system/product/build.prop",
                    "/system_root/system/build.prop",
                    "/system_ext/build.prop",
                    "/odm/etc/build.prop",
                    "/vendor/build.prop"
                };
                for (int i = 0; i < array.Length; i++)
                {
                    ADBService.ReplaceBuildProp(array[i], buildProp.info, deviceId);
                }
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool SavePixel12DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(16).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp11 buildProp = new BuildProp11(deviceModel);
                string[] array = new string[]
                {
                    "/default.prop",
                    "/product/etc/build.prop",
                    "/system_root/system/build.prop",
                    "/system_ext/etc/build.prop",
                    "/odm/etc/build.prop",
                    "/vendor/build.prop",
                    "/vendor/vendor_dlkm/build.prop"
                };
                for (int i = 0; i < array.Length; i++)
                {
                    ADBService.ReplaceBuildProp(array[i], buildProp.info, deviceId);
                }
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool SaveAndr9DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                deviceModel.SerialNo = RandomService.randomHexCharacters(RandomService.randomInRange(8, 13)).ToLower();
                ADBService.CreateTempFolder(deviceId);
                BuildProp9 buildProp = new BuildProp9(deviceModel);
                string[] array = new string[]
                {
                    "/default.prop",
                    "/system/build.prop",
                    "/system/vendor/build.prop",
                    "/system/default.prop",
                    "/system/system/build.prop",
                    "/system/system/vendor/build.prop"
                };
                foreach (string text in array)
                {
                    bool flag = ADBService.isPathExists(deviceId, text);
                    if (flag)
                    {
                        ADBService.ChangeBuildPropInTWRP(deviceId, text, buildProp.info);
                        ADBService.resetSEContext(text, deviceId);
                    }
                }
                ADBService.FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (isFakeWifiMacAddr)
                {
                    ADBService.FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                }
                ADBService.ChangeDeviceSettingInTWRP(deviceId, deviceModel, isFakeSim);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static void ChangeDeviceSettingInTWRP(string deviceId, DeviceModel device, bool isFakeSim)
        {
            try{
                ADBService.CreateTempFolder(deviceId);
                string text = "/data/system/users/0/settings_global.xml";
                string text2 = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), deviceId, "settings_global.xml");
                ADBService.pullOrPushFile(FileTransferAction.PULL, text, text2, deviceId);
                bool flag = File.Exists(text2);
                if (flag)
                {
                    XmlService.editSettingsValue(text2, "device_name", "value", device.Model);
                    XmlService.editSettingsValue(text2, "device_name", "defaultValue", device.Model);
                    XmlService.editSettingsValue(text2, "device_name", "package", "android");
                    XmlService.addOrEditSettingsValue(text2, Constants.GlobalAndroidSettings.HARDWARE_SERIALNO, "value", device.SerialNo);
                    XmlService.addOrEditSettingsValue(text2, Constants.GlobalAndroidSettings.IMEI0, "value", device.Imei);
                    XmlService.addOrEditSettingsValue(text2, Constants.GlobalAndroidSettings.IMEI1, "value", device.Imei1);
                    XmlService.addOrEditSettingsValue(text2, Constants.GlobalAndroidSettings.ANDROID_ID, "value", device.AndroidId);
                    if (isFakeSim)
                    {
                        ADBService.FakeSIMInfoAdr9(device, deviceId);
                    }
                    else
                    {
                        ADBService.DeleteSIMInfoAdr9(deviceId);
                    }
                    ADBService.pullOrPushFile(FileTransferAction.PUSH, text2, text, deviceId);
                    File.Delete(text2);
                }
                bool flag2 = !string.IsNullOrEmpty(device.AndroidId);
                if (flag2)
                {
                    string text3 = "/data/system/users/0/settings_secure.xml";
                    string text4 = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), deviceId, "settings_secure.xml");
                    ADBService.pullOrPushFile(FileTransferAction.PULL, text3, text4, deviceId);
                    bool flag3 = File.Exists(text4);
                    if (flag3)
                    {
                        XmlService.editSettingsValue(text4, "android_id", "value", device.AndroidId);
                        XmlService.editSettingsValue(text4, "android_id", "defaultValue", device.AndroidId);
                        XmlService.editSettingsValue(text4, "android_id", "package", "android");
                        ADBService.pullOrPushFile(FileTransferAction.PUSH, text4, text3, deviceId);
                        File.Delete(text4);
                    }
                }
            }
            finally
            {
                ADBService.DeleteTempFolder(deviceId);
            }
        }

        public static void FakeSIMInfoAdr9(DeviceModel device, string deviceId)
        {
            ADBService.FakeSIMInfo(device, deviceId);
            string xmlPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), deviceId, "settings_global.xml");
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_NUMERIC, "value", device.SimOperatorNumeric);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_COUNTRY, "value", device.SimOperatorCountry);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_NAME, "value", device.SimOperatorName);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NUMERIC, "value", device.SimOperatorNumeric);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_COUNTRY, "value", device.SimOperatorCountry);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NAME, "value", device.SimOperatorName);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_PHONE_NUMBER, "value", device.SimPhoneNumber);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.ICCID, "value", device.ICCID);
            XmlService.addOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.IMSI, "value", device.IMSI);
        }

        public static void FakeSIMInfo(DeviceModel device, string deviceId)
        {
            string text = ADBService.FindMiInfoFolder(deviceId);
            bool flag = !ADBService.isPathExists(deviceId, text);
            if (flag)
            {
                text = ADBService.CreateMiInfo(device, true);
            }
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimPhoneNumber),
                "' > ",
                text,
                "/phone_number\""
            }), deviceId, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.IMSI),
                "' > ",
                text,
                "/imsi\""
            }), deviceId, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.ICCID),
                "' > ",
                text,
                "/iccid\""
            }), deviceId, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimOperatorName),
                "' > ",
                text,
                "/network_name\""
            }), deviceId, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimOperatorCountry),
                "' > ",
                text,
                "/network_country\""
            }), deviceId, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimOperatorNumeric),
                "' > ",
                text,
                "/network_numeric\""
            }), deviceId, 5000);
        }

        // Token: 0x06000079 RID: 121 RVA: 0x00007FD4 File Offset: 0x000061D4
        public static void DeleteSIMInfoAdr9(string deviceId)
        {
            string text = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), deviceId, "settings_global.xml");
            bool flag = File.Exists(text);
            if (flag)
            {
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.SIM_OPERATOR_NUMERIC);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.SIM_OPERATOR_COUNTRY);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.SIM_OPERATOR_NAME);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NUMERIC);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_COUNTRY);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NAME);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.SIM_PHONE_NUMBER);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.ICCID);
                XmlService.deleteSettingsByName(text, Constants.GlobalAndroidSettings.IMSI);
            }
        }

        // Token: 0x0600007A RID: 122 RVA: 0x00008078 File Offset: 0x00006278
        private static string GenerateMacAddressToPersistentString(string macAddress)
        {
            string result;
            try
            {
                StringBuilder stringBuilder = new StringBuilder();
                int num = Convert.ToInt32(macAddress.Substring(macAddress.LastIndexOf(':') + 1), 16);
                for (int i = 0; i < 4; i++)
                {
                    string str = num++.ToString("x2");
                    string[] array = macAddress.Split(new char[]
                    {
                        ':'
                    });
                    for (int j = 0; j < array.Length - 1; j++)
                    {
                        stringBuilder.Append("\\x" + array[j]);
                    }
                    stringBuilder.Append("\\x" + str);
                }
                result = stringBuilder.ToString();
            }
            catch
            {
                result = string.Empty;
            }
            return result;
        }

        // Token: 0x0600007B RID: 123 RVA: 0x0000814C File Offset: 0x0000634C
        public static void FakeWifiMacAddress(string macAddress, string deviceId)
        {
            string text = ADBService.GenerateMacAddressToPersistentString(macAddress);
            bool flag = !string.IsNullOrEmpty(text);
            if (flag)
            {
                ADBService.runCMD("shell \"printf '%b' '" + text + "' > /persist/wlan_mac.bin\"", deviceId);
                ADBService.runCMD("shell chmod 644 /persist/wlan_mac.bin", deviceId);
            }
        }

        // Token: 0x0600007C RID: 124 RVA: 0x00008194 File Offset: 0x00006394
        public static string GetSetting(string key, string deviceId)
        {
            string text = ADBService.runCMD("shell settings get global " + key, deviceId).Trim();
            bool flag = text.Equals("null");
            string result;
            if (flag)
            {
                result = string.Empty;
            }
            else
            {
                result = text;
            }
            return result;
        }

        // Token: 0x0600007D RID: 125 RVA: 0x000081D8 File Offset: 0x000063D8
        public static string GetInfoFromMiInfoFolder(string key, string deviceId)
        {
            string text = ADBService.runCMD("shell cat " + key, deviceId).Trim();
            bool flag = text.Equals("null");
            string result;
            if (flag)
            {
                result = string.Empty;
            }
            else
            {
                result = AESService.Decrypt(text);
            }
            return result;
        }

        // Token: 0x0600007E RID: 126 RVA: 0x0000821F File Offset: 0x0000641F
        public static void RestartZygoteService(string deviceId)
        {
            ADBService.RunCMDNoReturn("shell setprop ctl.restart zygote", deviceId, 5000);
        }

        // Token: 0x0600007F RID: 127 RVA: 0x00008233 File Offset: 0x00006433
        public static void SetTimezone(string deviceId, string timezone)
        {
            ADBService.RunCMDNoReturn("shell settings put global auto_time_zone 0", deviceId, 5000);
            Thread.Sleep(1000);
            ADBService.RunCMDNoReturn("shell service call alarm 3 s16 " + timezone, deviceId, 5000);
        }
        public static void SetLocale(string deviceId,string language,string localeLanguage,string localeCountry)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                return;
            }

            language = language?.Trim() ?? string.Empty;
            localeLanguage = localeLanguage?.Trim().ToLower() ?? string.Empty;
            localeCountry = localeCountry?.Trim().ToUpper() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(language))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(localeLanguage) || string.IsNullOrWhiteSpace(localeCountry))
            {
                string[] parts = language.Split(
                    new[] { '-', '_' },
                    StringSplitOptions.RemoveEmptyEntries
                );

                if (string.IsNullOrWhiteSpace(localeLanguage) && parts.Length > 0)
                {
                    localeLanguage = parts[0].Trim().ToLower();
                }

                if (string.IsNullOrWhiteSpace(localeCountry) && parts.Length > 1)
                {
                    localeCountry = parts[1].Trim().ToUpper();
                }
            }

            if (string.IsNullOrWhiteSpace(localeLanguage))
            {
                return;
            }

            string finalLocale = string.IsNullOrWhiteSpace(localeCountry)
                ? localeLanguage
                : $"{localeLanguage}-{localeCountry}";

            ADBService.RunCMDNoReturn($"shell settings put system system_locales {finalLocale}", deviceId, 5000);
            ADBService.RunCMDNoReturn($"shell settings put system system_locale {finalLocale}", deviceId, 5000);

            ADBService.RunCMDNoReturn($"shell setprop persist.sys.language {localeLanguage}", deviceId, 5000);

            if (!string.IsNullOrWhiteSpace(localeCountry))
            {
                ADBService.RunCMDNoReturn($"shell setprop persist.sys.country {localeCountry}", deviceId, 5000);
            }

            
            ADBService.RunCMDNoReturn($"shell setprop persist.sys.locale {finalLocale}", deviceId, 5000);
            
            //thông báo hệ thống locale đã thay đổi, để một số app / service reload lại language
            ADBService.RunCMDNoReturn("shell am broadcast -a android.intent.action.LOCALE_CHANGED", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell setprop ctl.restart zygote", deviceId, 5000);
        }

        public static void SetScreenLock(string deviceId, bool unLock)
        {
            ADBService.RunCMDNoReturn("shell locksettings set-disabled " + unLock.ToString(), deviceId, 5000);
        }

        public static bool UninstallPackage(string package, string deviceId)
        {
            bool flag = !string.IsNullOrEmpty(package);
            return flag && ADBService.runCMD("shell pm uninstall " + package, deviceId).Contains("Success");
        }

        public static bool InstallPackages(string[] apkFilePaths, string deviceId)
        {
            foreach (string text in apkFilePaths)
            {
                bool flag = !string.IsNullOrEmpty(text) && File.Exists(text);
                if (flag)
                {
                    ADBService.runCMD("install \"" + text + "\"", deviceId);
                }
            }
            return true;
        }

        public static bool InstallApk(string apkFilePath, string deviceId)
        {
            string result = ADBService.runCMD(
                $"install \"{apkFilePath}\"",
                deviceId
            );

            return result
                .Split(
                    new[] { "\r\n", "\n", "\r" },
                    StringSplitOptions.RemoveEmptyEntries
                )
                .Any(line =>
                    string.Equals(
                        line.Trim(),
                        "Success",
                        StringComparison.OrdinalIgnoreCase
                    )
                );
        }

        public static void UninstallPackageInTWRP(string package, string deviceId, int version = 10)
        {
            bool flag = !string.IsNullOrEmpty(package);
            if (flag)
            {
                ADBService.RunCMDNoReturn("shell rm -rf /data/app/" + package + "*", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /data/data/" + package + "*", deviceId, 5000);
                ADBService.deleteDataUserApp(deviceId, package, version);
            }
        }

        public static void ChangeHttpProxy(string IP, string deviceId)
        {
            ADBService.RunCMDNoReturn("shell settings put global http_proxy " + IP, deviceId, 5000);
        }

        public static void ChangeCpidngSocks(string socks, string deviceId, bool offWifi = false)
        {
            if (offWifi)
            {
                ADBService.SetWifiState(false, deviceId);
                Thread.Sleep(100);
            }
            ADBService.RunCMDNoReturn("shell am start -S -n org.cpidng.production/.MainActivity --es cpidngsocks " + socks, deviceId, 5000);
            ScriptOperatorService.touchByText("org.cpidng.production:id/switch_action_button", deviceId);
            ScriptOperatorService.touchByTextOnlyOne("OK", deviceId);
            if (offWifi)
            {
                ADBService.SetWifiState(true, deviceId);
            }
        }

        public static void OpenLink(string url, string deviceIP)
        {
            ADBService.RunCMDNoReturn(string.Format("shell am start -a android.intent.action.VIEW -d \"{0}\"", string.Join("\\&", url.Split(new char[]
            {
                '&'
            }, StringSplitOptions.RemoveEmptyEntries))), deviceIP, 5000);
        }

        public static void BackUpInTWRP(DeviceModel device, string folderPath = "", string fileName = "", string[] list3rdPackages = null)
        {
            string deviceId = device.DeviceId;
            int originOS = device.OriginOS;
            ADBService.RemoveBeforeBackup(deviceId);
            ADBService.RunCMDNoReturn("shell mkdir /data/backup", deviceId, 5000);
            string text = string.Empty;
            bool flag = list3rdPackages != null;
            if (flag)
            {
                foreach (string str in list3rdPackages)
                {
                    text = text + " " + (string.Empty + " /data/data/" + str + " /data/user_de/0/" + str + " /sdcard/Android/data/" + str + " /data/misc/profiles/cur/0/" + str + " /data/misc/profiles/ref/" + str);
                }
            }
            string str2;
            switch (originOS)
            {
                case 9:
                    str2 = Constants.BackUpFolderList.GetListBackUpFolderAndroid9();
                    break;
                case 10:
                    str2 = Constants.BackUpFolderList.GetListBackUpFolderAndroid10();
                    break;
                case 11:
                    str2 = Constants.BackUpFolderList.GetListBackUpFolderAndroid11();
                    break;
                default:
                    str2 = Constants.BackUpFolderList.GetListBackUpFolderAndroid12();
                    break;
            }
            string text2 = str2 + " " + text;
            bool flag2 = originOS != 11;
            if (flag2)
            {
                ADBService.pullOrPushFile(FileTransferAction.PUSH, Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Resources\\data"), "/sbin/toybox", deviceId);
                Thread.Sleep(100);
                ADBService.RunCMDNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
                Thread.Sleep(100);
                ADBService.RunCMDNoReturn(string.Concat(new string[]
                {
                    "shell toybox tar -zcvf /data/backup/",
                    fileName,
                    ".tar.gz ",
                    text2,
                    "  "
                }), deviceId, -1);
            }
            else
            {
                bool flag3 = originOS == 11;
                if (flag3)
                {
                    ADBService.RunCMDNoReturn(string.Concat(new string[]
                    {
                        "shell tar -zcvf /data/backup/",
                        fileName,
                        ".tar.gz ",
                        text2,
                        "  "
                    }), deviceId, -1);
                }
            }
            bool flag4 = originOS != 10;
            if (flag4)
            {
            }
            FileTransferAction action = FileTransferAction.PULL;
            string destinationPath = Path.Combine(folderPath, fileName + ".mcbk");
            ADBService.pullOrPushFile(action, "/data/backup/" + fileName + ".tar.gz", destinationPath, deviceId);
            ADBService.RunCMDNoReturn("shell rm -rf /data/backup/" + fileName + ".tar.gz ", deviceId, 5000);
        }

        public static void BackUpFullInTWRP(DeviceModel device, string folderPath = "", string fileName = "")
        {
            string deviceId = device.DeviceId;
            int originOS = device.OriginOS;
            ADBService.RemoveBeforeBackup(deviceId);
            bool flag = originOS != 11;
            if (flag)
            {
                ADBService.pullOrPushFile(FileTransferAction.PUSH, Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Resources\\data"), "/sbin/toybox", deviceId);
                Thread.Sleep(100);
                ADBService.RunCMDNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
                Thread.Sleep(100);
            }
            string text = ADBService.FindMiInfoFolder(deviceId);
            bool flag2 = !string.IsNullOrEmpty(text);
            if (flag2)
            {
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
                ADBService.runCMD("shell cp -r " + text + " /sdcard/info", deviceId);
                ADBService.RunCMDNoReturn(string.Format("shell tar -zcvf /sdcard/info.tar.gz /sdcard/info", fileName), deviceId, -1);
                ADBService.pullOrPushFile(FileTransferAction.PULL, "/sdcard/info.tar.gz", Path.Combine(folderPath, "info.rar"), deviceId);
            }
            ADBService.runCMD("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            ADBService.runCMD("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            ADBService.runCMD("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            ADBService.runCMD("shell twrp backup D BackupFull", deviceId);
            Thread.Sleep(1000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            Thread.Sleep(100);
            ADBService.runCMD("shell cp -r /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull /sdcard/", deviceId);
            bool flag3 = !ADBService.isPathExists(deviceId, "/sdcard/BackupFull");
            if (flag3)
            {
                ADBService.runCMD("shell cp -r /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull /sdcard/", deviceId);
            }
            ADBService.runCMD("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            ADBService.RunCMDNoReturn("shell tar -zcvf \"/sdcard/" + fileName + ".tar.gz\" \"/sdcard/BackupFull\"", deviceId, -1);
            Thread.Sleep(300);
            FileTransferAction action = FileTransferAction.PULL;
            string destinationPath = Path.Combine(folderPath, fileName + ".mcbk");
            ADBService.pullOrPushFile(action, "/sdcard/" + fileName + ".tar.gz", destinationPath, deviceId);
            ADBService.RunCMDNoReturn("shell rm -rf /data/backup/*", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/" + fileName + ".tar.gz", deviceId, 5000);
        }

        private static void RemoveBeforeBackup(string deviceId)
        {
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/syncmanager-log/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/usagestats/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/procstats/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/netstats/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/dropbox/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/graphicsstats/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/com.android.vending/cache/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/com.android.vending/code_cache\"", deviceId, 5000);
        }

        public static DeviceModel RestoreInTWRP(DeviceModel device, string[] cusPackagesFromDescriptionFile, string fileBackUpPathIncludeName, bool deepClean, string lat = "", string lon = "")
        {
            DeviceModel deviceModel = null;
            string deviceId = device.DeviceId;
            ADBService.DeleteMiInfo(deviceId);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system_de/0/* /data/system_ce/0/*\"", deviceId, 5000);
            ADBService.pullOrPushFile(FileTransferAction.PUSH, Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Resources\\data"), "/sbin/toybox", deviceId);
            Thread.Sleep(100);
            ADBService.RunCMDNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
            Thread.Sleep(100);
            List<DeviceModel.UID3rdPackage> uidofCurrent3rdPackage = ADBService.GetUIDOfCurrent3rdPackage(cusPackagesFromDescriptionFile, device.OriginOS, deviceId);
            ADBService.cleanGMSPackagesAndAccounts(deviceId, device.OriginOS, string.Empty, deepClean);
            ADBService.WipePackagesInTWRPAfterChangeInfo(ADBService.LoadConfigForCurrentDevices(deviceId).Wipe_Packages, deviceId);
            bool flag = cusPackagesFromDescriptionFile != null && cusPackagesFromDescriptionFile.Length != 0;
            if (flag)
            {
                ADBService.WipePackagesInTWRPAfterChangeInfo(cusPackagesFromDescriptionFile, deviceId);
            }
            string fileName = Path.GetFileName(fileBackUpPathIncludeName);
            fileName.Replace(".mcbk", "");
            string str = fileName.Replace(".omcbk", "") + ".tar.gz";
            ADBService.pullOrPushFile(FileTransferAction.PUSH, fileBackUpPathIncludeName, "/data/backup/" + str, deviceId);
            bool flag2 = device.PhoneType == PhoneType.XiaoMiA1;
            if (flag2)
            {
                ADBService.RunCMDNoReturn("shell toybox tar -xvf /data/backup/" + str + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid9(), deviceId, -1);
            }
            else
            {
                bool flag3 = device.PhoneType == PhoneType.XiaoMiA1New;
                if (flag3)
                {
                    ADBService.RunCMDNoReturn("shell toybox tar -xvf /data/backup/" + str + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid10(), deviceId, -1);
                }
                else
                {
                    bool flag4 = device.PhoneType == PhoneType.SamsungS9;
                    if (flag4)
                    {
                        ADBService.RunCMDNoReturn("shell toybox tar -xvf /data/backup/" + str + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid10(), deviceId, -1);
                    }
                    else
                    {
                        bool flag5 = device.PhoneType == PhoneType.SamsungS9New;
                        if (flag5)
                        {
                            ADBService.RunCMDNoReturn("shell toybox tar -xvf /data/backup/" + str + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid12(), deviceId, -1);
                        }
                        else
                        {
                            bool flag6 = device.PhoneType > PhoneType.Unknow;
                            if (flag6)
                            {
                                ADBService.RunCMDNoReturn("shell tar -xvf /data/backup/" + str + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid11(), deviceId, -1);
                            }
                        }
                    }
                }
            }
            string text = ADBService.FindMiInfoFolder(deviceId);
            bool flag7 = !string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon);
            if (flag7)
            {
                ADBService.RemoveFile(text + "/latitude", deviceId);
                ADBService.RemoveFile(text + "/longitude", deviceId);
                ADBService.RunCMDNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lat),
                    "' > ",
                    text,
                    "/latitude\""
                }), deviceId, 5000);
                ADBService.RunCMDNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lon),
                    "' > ",
                    text,
                    "/longitude\""
                }), deviceId, 5000);
            }
            bool flag8 = !string.IsNullOrEmpty(text);
            if (flag8)
            {
                deviceModel = ADBService.GetDeviceModelFromMiInfoFolder(deviceId);
                bool flag9 = deviceModel != null;
                if (flag9)
                {
                    bool flag10 = device.PhoneType == PhoneType.XiaoMiA1;
                    if (flag10)
                    {
                        string[] array = new string[]
                        {
                            "/default.prop",
                            "/system/build.prop",
                            "/system/vendor/build.prop",
                            "/system/default.prop",
                            "/system/system/build.prop",
                            "/system/system/vendor/build.prop"
                        };
                        BuildProp9 buildProp = new BuildProp9(deviceModel);
                        string[] array2 = array;
                        foreach (string text2 in array2)
                        {
                            bool flag11 = ADBService.isPathExists(deviceId, text2);
                            if (flag11)
                            {
                                ADBService.ChangeBuildPropInTWRP(deviceId, text2, buildProp.info);
                                ADBService.resetSEContext(text2, deviceId);
                            }
                        }
                        bool flag12 = !string.IsNullOrEmpty(deviceModel.PhoneMacAddress);
                        if (flag12)
                        {
                            ADBService.FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                        }
                    }
                    else
                    {
                        bool flag13 = device.PhoneType == PhoneType.XiaoMiA1New;
                        if (flag13)
                        {
                            BuildProp10A1 buildProp10A = new BuildProp10A1(deviceModel);
                            string[] array4 = new string[]
                            {
                                "default.prop",
                                "/system/product/build.prop",
                                "/system/vendor/odm/etc/build.prop",
                                "/system/build.prop",
                                "/system/vendor/build.prop"
                            };
                            foreach (string text3 in array4)
                            {
                                ADBService.ChangeBuildPropInTWRP(deviceId, text3, buildProp10A.info);
                                ADBService.resetSEContext(text3, deviceId);
                            }
                            bool flag14 = !string.IsNullOrEmpty(deviceModel.PhoneMacAddress);
                            if (flag14)
                            {
                                ADBService.FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                            }
                            ADBService.SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel.PhoneMacAddress));
                        }
                        else
                        {
                            bool flag15 = device.PhoneType == PhoneType.SamsungS9;
                            if (flag15)
                            {
                                BuildProp10 buildProp2 = new BuildProp10(deviceModel);
                                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                                string[] array6 = new string[]
                                {
                                    "default.prop",
                                    "/system/product/build.prop",
                                    "/vendor/odm/etc/build.prop",
                                    "/system/build.prop",
                                    "/vendor/build.prop"
                                };
                                foreach (string text4 in array6)
                                {
                                    ADBService.ChangeBuildPropInTWRP(deviceId, text4, buildProp2.info);
                                    ADBService.RemoveBuildProp(text4, removeBuildProp.info, deviceId);
                                    ADBService.resetSEContext(text4, deviceId);
                                }
                                ADBService.SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel.PhoneMacAddress));
                            }
                            else
                            {
                                bool flag16 = device.PhoneType == PhoneType.SamsungS9New;
                                if (flag16)
                                {
                                    BuildProp12 buildProp3 = new BuildProp12(deviceModel);
                                    RemoveBuildProp10 removeBuildProp2 = new RemoveBuildProp10();
                                    string[] array8 = new string[]
                                    {
                                        "/odm/build.prop",
                                        "/odm/etc/build.prop",
                                        "/system/build.prop",
                                        "/system/product/etc/build.prop",
                                        "/system/system_ext/etc/build.prop",
                                        "/vendor/build.prop",
                                        "/vendor/vendor_dlkm/etc/build.prop",
                                        "/vendor/odm/etc/build.prop"
                                    };
                                    foreach (string text5 in array8)
                                    {
                                        ADBService.ChangeBuildPropInTWRP(deviceId, text5, buildProp3.info);
                                        ADBService.RemoveBuildProp(text5, removeBuildProp2.info, deviceId);
                                        ADBService.resetSEContext(text5, deviceId);
                                    }
                                }
                                else
                                {
                                    bool flag17 = device.OriginOS == 11;
                                    if (flag17)
                                    {
                                        BuildProp11 buildProp4 = new BuildProp11(deviceModel);
                                        string[] array10 = new string[]
                                        {
                                            "/system_root/system/product/build.prop",
                                            "/system_root/system/build.prop",
                                            "/system_ext/build.prop",
                                            "/odm/etc/build.prop",
                                            "/vendor/build.prop"
                                        };
                                        foreach (string text6 in array10)
                                        {
                                            ADBService.ReplaceBuildProp(text6, buildProp4.info, deviceId);
                                            ADBService.resetSEContext(text6, deviceId);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            foreach (DeviceModel.UID3rdPackage uid3rdPackage in uidofCurrent3rdPackage)
            {
                bool flag18 = !string.IsNullOrEmpty(uid3rdPackage.PackageName) && !string.IsNullOrEmpty(uid3rdPackage.UID);
                if (flag18)
                {
                    ADBService.SetOwnerIDApp(uid3rdPackage.UID, uid3rdPackage.PackageName, deviceId);
                }
            }
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/users/0/runtime-permissions* /data/system/users/0/wallpaper* /data/data/com.android.vending/cache/* /data/data/com.android.vending/code_cache/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /data/backup/" + str, deviceId, 5000);
            return deviceModel;
        }

        public static DeviceModel RestoreFullInTWRP(DeviceModel device, string fileBackUpPathIncludeName, bool deepClean, string lat = "", string lon = "")
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            DeviceModel deviceModel = null;
            string deviceId = device.DeviceId;
            ADBService.DeleteMiInfo(deviceId);
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system_de/0/* /data/system_ce/0/*\"", deviceId, 5000);
            ADBService.pullOrPushFile(FileTransferAction.PUSH, Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Resources\\data"), "/sbin/toybox", deviceId);
            Thread.Sleep(100);
            ADBService.RunCMDNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
            Thread.Sleep(100);
            ADBService.cleanGMSPackagesAndAccounts(deviceId, device.OriginOS, string.Empty, deepClean);
            ADBService.WipePackagesInTWRPAfterChangeInfo(ADBService.LoadConfigForCurrentDevices(deviceId).Wipe_Packages, deviceId);
            string str = Path.GetFileName(fileBackUpPathIncludeName).Replace(".mcbk", "").Replace(".omcbk", "") + ".tar.gz";
            string sourcePath = Path.Combine(Path.GetDirectoryName(fileBackUpPathIncludeName), "info.rar");
            ADBService.pullOrPushFile(FileTransferAction.PUSH, fileBackUpPathIncludeName, "/sdcard/" + str, deviceId);
            ADBService.pullOrPushFile(FileTransferAction.PUSH, sourcePath, "/sdcard/info.tar.gz", deviceId);
            ADBService.RunCMDNoReturn("shell tar -xvf /sdcard/" + str, deviceId, -1);
            ADBService.RunCMDNoReturn("shell tar -xvf /sdcard/info.tar.gz", deviceId, -1);
            ADBService.RunCMDNoReturn("shell twrp restore /sdcard/BackupFull", deviceId, -1);
            ADBService.MountFolderBeforeChange(deviceId, true);
            string text = ADBService.CreateMiInfo(device, true);
            bool flag = !string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon);
            if (flag)
            {
                ADBService.RemoveFile(text + "/latitude", deviceId);
                ADBService.RemoveFile(text + "/longitude", deviceId);
                ADBService.RunCMDNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lat),
                    "' > ",
                    text,
                    "/latitude\""
                }), deviceId, 5000);
                ADBService.RunCMDNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lon),
                    "' > ",
                    text,
                    "/longitude\""
                }), deviceId, 5000);
            }
            ADBService.runCMD("shell cp -r /sdcard/info/* " + text, deviceId);
            bool flag2 = !string.IsNullOrEmpty(text);
            if (flag2)
            {
                deviceModel = ADBService.GetDeviceModelFromMiInfoFolder(deviceId);
                bool flag3 = deviceModel != null;
                if (flag3)
                {
                    bool flag4 = device.PhoneType == PhoneType.XiaoMiA1;
                    if (flag4)
                    {
                        string[] array = new string[]
                        {
                            "/default.prop",
                            "/system/build.prop",
                            "/system/vendor/build.prop",
                            "/system/default.prop",
                            "/system/system/build.prop",
                            "/system/system/vendor/build.prop"
                        };
                        BuildProp9 buildProp = new BuildProp9(deviceModel);
                        string[] array2 = array;
                        foreach (string text2 in array2)
                        {
                            bool flag5 = ADBService.isPathExists(deviceId, text2);
                            if (flag5)
                            {
                                ADBService.ChangeBuildPropInTWRP(deviceId, text2, buildProp.info);
                                ADBService.resetSEContext(text2, deviceId);
                            }
                        }
                        bool flag6 = !string.IsNullOrEmpty(deviceModel.PhoneMacAddress);
                        if (flag6)
                        {
                            ADBService.FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                        }
                    }
                    else
                    {
                        bool flag7 = device.PhoneType == PhoneType.XiaoMiA1New;
                        if (flag7)
                        {
                            BuildProp10A1 buildProp10A = new BuildProp10A1(deviceModel);
                            string[] array4 = new string[]
                            {
                                "default.prop",
                                "/system/product/build.prop",
                                "/system/vendor/odm/etc/build.prop",
                                "/system/build.prop",
                                "/system/vendor/build.prop"
                            };
                            foreach (string text3 in array4)
                            {
                                ADBService.ChangeBuildPropInTWRP(deviceId, text3, buildProp10A.info);
                                ADBService.resetSEContext(text3, deviceId);
                            }
                            bool flag8 = !string.IsNullOrEmpty(deviceModel.PhoneMacAddress);
                            if (flag8)
                            {
                                ADBService.FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                            }
                            ADBService.SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel.PhoneMacAddress));
                        }
                        else
                        {
                            bool flag9 = device.PhoneType == PhoneType.SamsungS9;
                            if (flag9)
                            {
                                BuildProp10 buildProp2 = new BuildProp10(deviceModel);
                                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                                string[] array6 = new string[]
                                {
                                    "default.prop",
                                    "/system/product/build.prop",
                                    "/vendor/odm/etc/build.prop",
                                    "/system/build.prop",
                                    "/vendor/build.prop"
                                };
                                foreach (string text4 in array6)
                                {
                                    ADBService.ChangeBuildPropInTWRP(deviceId, text4, buildProp2.info);
                                    ADBService.RemoveBuildProp(text4, removeBuildProp.info, deviceId);
                                    ADBService.resetSEContext(text4, deviceId);
                                }
                                ADBService.SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel.PhoneMacAddress));
                            }
                            else
                            {
                                bool flag10 = device.PhoneType == PhoneType.SamsungS9New;
                                if (flag10)
                                {
                                    BuildProp12 buildProp3 = new BuildProp12(deviceModel);
                                    RemoveBuildProp10 removeBuildProp2 = new RemoveBuildProp10();
                                    string[] array8 = new string[]
                                    {
                                        "/odm/build.prop",
                                        "/odm/etc/build.prop",
                                        "/system/build.prop",
                                        "/system/product/etc/build.prop",
                                        "/system/system_ext/etc/build.prop",
                                        "/vendor/build.prop",
                                        "/vendor/vendor_dlkm/etc/build.prop",
                                        "/vendor/odm/etc/build.prop"
                                    };
                                    foreach (string text5 in array8)
                                    {
                                        ADBService.ChangeBuildPropInTWRP(deviceId, text5, buildProp3.info);
                                        ADBService.RemoveBuildProp(text5, removeBuildProp2.info, deviceId);
                                        ADBService.resetSEContext(text5, deviceId);
                                    }
                                }
                                else
                                {
                                    bool flag11 = device.OriginOS == 11;
                                    if (flag11)
                                    {
                                        BuildProp11 buildProp4 = new BuildProp11(deviceModel);
                                        string[] array10 = new string[]
                                        {
                                            "/system_root/system/product/build.prop",
                                            "/system_root/system/build.prop",
                                            "/system_ext/build.prop",
                                            "/odm/etc/build.prop",
                                            "/vendor/build.prop"
                                        };
                                        foreach (string text6 in array10)
                                        {
                                            ADBService.ReplaceBuildProp(text6, buildProp4.info, deviceId);
                                            ADBService.resetSEContext(text6, deviceId);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            ADBService.RunCMDNoReturn("shell \"rm -rf /data/system/users/0/runtime-permissions* /data/system/users/0/wallpaper* /data/data/com.android.vending/cache/* /data/data/com.android.vending/code_cache/*\"", deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/" + str, deviceId, 5000);
            ADBService.RunCMDNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            stopwatch.Stop();
            Console.WriteLine("time: {0}s", stopwatch.Elapsed.TotalSeconds);
            return deviceModel;
        }

        private static DeviceConfigModel LoadConfigForCurrentDevices(string serial)
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "MiChanger", "config", "configs.json");
            DeviceConfigModel result;
            try
            {
                result = (JsonService<DeviceConfigModel>.LoadConfiguration(path).FirstOrDefault((DeviceConfigModel device) => device.Serial.Equals(serial)) ?? new DeviceConfigModel());
            }
            catch (Exception ex)
            {
                Console.WriteLine("load config exception: " + ex.Message);
                result = new DeviceConfigModel();
            }
            return result;
        }

        public static string GetCountry(string deviceId)
        {
            string text = ADBService.runCMD("shell getprop persist.sys.locale", deviceId);
            bool flag = !string.IsNullOrEmpty(text);
            string result;
            if (flag)
            {
                result = text.Trim().Split(new char[]
                {
                    '-'
                }).Last<string>();
            }
            else
            {
                result = "";
            }
            return result;
        }

        private static List<DeviceModel.UID3rdPackage> GetUIDOfCurrent3rdPackage(string[] list3rdPackages, int version, string deviceId)
        {
            List<DeviceModel.UID3rdPackage> list = new List<DeviceModel.UID3rdPackage>();
            list3rdPackages = list3rdPackages.Concat(new string[]
            {
                "com.google.android.gms",
                "com.google.android.gsf",
                "com.android.vending"
            }).ToArray<string>();
            try
            {
                string[] array = list3rdPackages;
                foreach (string text in array)
                {
                    bool flag = !string.IsNullOrEmpty(text);
                    if (flag)
                    {
                        DeviceModel.UID3rdPackage uid3rdPackage = new DeviceModel.UID3rdPackage();
                        uid3rdPackage.PackageName = text;
                        uid3rdPackage.UID = ADBService.GetOwnerIDFile("/data/data/" + text, deviceId);
                        bool flag2 = !string.IsNullOrEmpty(uid3rdPackage.UID);
                        if (flag2)
                        {
                            list.Add(uid3rdPackage);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return list;
        }

        private static string GetOwnerIDFile(string path, string deviceIP)
        {
            string result;
            try
            {
                string text = ADBService.runCMD("shell stat -c '%u%' " + path, deviceIP);
                bool flag = !string.IsNullOrEmpty(text);
                if (flag)
                {
                    result = Regex.Match(text, "\\d+").Value;
                }
                else
                {
                    result = Regex.Match(ADBService.runCMD("shell toybox stat -c '%u%' " + path, deviceIP), "\\d+").Value;
                }
            }
            catch (Exception)
            {
                result = string.Empty;
            }
            return result;
        }

        private static void SetOwnerIDApp(string ownerID, string packageName, string deviceIP)
        {
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                ":",
                ownerID,
                " /data/data/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /sdcard/Android/data/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /sdcard/Android/obb/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /data/misc/profiles/cur/0/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /data/misc/profiles/ref/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /data/user_de/0/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            ADBService.RunCMDNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /sdcard/Android/data/",
                packageName,
                "/\""
            }), deviceIP, 5000);
        }

        public static void ClearPackage(string packageName, string deviceId)
        {
            bool flag = !string.IsNullOrEmpty(packageName);
            if (flag)
            {
                ADBService.RunCMDNoReturn("shell pm clear " + packageName, deviceId, 5000);
            }
        }

        public static void ClearPackages(string[] packageNames, string deviceId)
        {
            foreach (string text in packageNames)
            {
                bool flag = !string.IsNullOrEmpty(text);
                if (flag)
                {
                    ADBService.RunCMDNoReturn("shell pm clear " + text, deviceId, 5000);
                }
            }
        }

        public static void CleanPackageTWRP(string packageName, string deviceId)
        {
            bool flag = !string.IsNullOrEmpty(packageName);
            if (flag)
            {
                ADBService.RunCMDNoReturn("shell \"rm -rf /data/data/" + packageName + "\"", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell \"rm -rf /data/user_de/0/" + packageName + "\"", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell \"rm -rf /data/user/0/" + packageName + "\"", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "\"", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + packageName + "\"", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + packageName + "\"", deviceId, 5000);
            }
        }

        public static void Shutdown()
        {
            ADBService.runCMD("kill-server", 0);
        }

        public static void InputKeyEvent(Constants.KeyEventCode code, string deviceId)
        {
            ADBService.RunCMDNoReturn(string.Format("shell input keyevent {0}", code), deviceId, 5000);
        }

        public static void ScreenCapture(string deviceId)
        {
            string text = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "capture");
            bool flag = !Directory.Exists(text);
            if (flag)
            {
                Directory.CreateDirectory(text);
            }
            ADBService.RunCMDNoReturn("shell screencap /mnt/sdcard/screencap.png", deviceId, 5000);
            ADBService.RunCMDNoReturn(string.Format("pull /mnt/sdcard/screencap.png {0}\\screencap-{1}.png", text, DateTime.Now.ToString("yyyy-MM-dd_HH-mm_ss")), deviceId, 5000);
            ADBService.RemoveFile("/mnt/sdcard/screencap.png", deviceId);
        }

        public static void RemoveFile(string source, string deviceIP)
        {
            ADBService.RunCMDNoReturn("shell \"rm -rf " + source + "\"", deviceIP, 5000);
        }

        public static void ClearGmail(string deviceId)
        {
            ADBService.RemoveFile("/data/system/graphicsstats/*", deviceId);
            ADBService.RemoveFile("/data/system/dropbox/*", deviceId);
            ADBService.RemoveFile("/data/system/netstats/*", deviceId);
            ADBService.RemoveFile("/data/system/procstats/*", deviceId);
            ADBService.RemoveFile("/data/system/usagestats/*", deviceId);
            ADBService.RemoveFile("/data/system/syncmanager-log/*", deviceId);
            ADBService.RemoveFile("/data/system/log-files.xml", deviceId);
            ADBService.RemoveFile("/data/system/last-header.txt", deviceId);
            ADBService.RemoveFile("/data/system/last-fstrim", deviceId);
            ADBService.RemoveFile("/data/system/entropy.dat", deviceId);
            ADBService.RemoveFile("/data/system/appops.xml", deviceId);
            ADBService.RemoveFile("/data/system/cachequota.xml", deviceId);
            ADBService.RemoveFile("/data/system/device_policies.xml", deviceId);
            ADBService.RemoveFile("/data/system/diskstats_cache.json", deviceId);
            ADBService.RemoveFile("/data/system/job", deviceId);
            ADBService.RemoveFile("/data/system/notification_log*", deviceId);
            ADBService.RemoveFile("/data/system/profiles.xml", deviceId);
            ADBService.RemoveFile("/data/system/slice", deviceId);
            ADBService.RemoveFile("/data/system/sync", deviceId);
            ADBService.RemoveFile("/data/system/watchlist*", deviceId);
            ADBService.RemoveFile("/data/system/uiderrors.txt", deviceId);
            ADBService.RemoveFile("/data/system/users/0/registered_services", deviceId);
            ADBService.RemoveFile("/data/local/*", deviceId);
            ADBService.RemoveFile("/data/drm", deviceId);
            ADBService.RemoveFile("/data/anr", deviceId);
            ADBService.RemoveFile("/data/backup", deviceId);
            ADBService.RemoveFile("/data/system_ce/0/accounts*", deviceId);
            ADBService.RemoveFile("/data/system_ce/0/recent*", deviceId);
            ADBService.RemoveFile("/data/system_de/0/accounts*", deviceId);
            ADBService.RemoveFile("/data/system/users/0/settings_ssaid.xml", deviceId);
            ADBService.RemoveFile("/data/tombstones", deviceId);
            ADBService.RemoveFile("/data/system_de/0/persisted_taskIds.txt", deviceId);
        }

        public static PhoneType GetPhoneType(string deviceId, DeviceStatus status)
        {
            if (status == DeviceStatus.Online)
            {
                string text = ADBService.runCMD("shell getprop dev.cpidng.type", deviceId)
                    .Replace("\n", string.Empty)
                    .Replace("\r", string.Empty);

                if (!string.IsNullOrEmpty(text))
                {
                    switch (text)
                    {
                        case "a1":
                            return PhoneType.XiaoMiA1;

                        case "px3_new":
                            return PhoneType.Pixel3;

                        case "px3a_new":
                            return PhoneType.Pixel3a;

                        case "px3axl_new":
                            return PhoneType.Pixel3aXL;

                        case "px3xl_new":
                            return PhoneType.Pixel3XL;

                        case "px4_new":
                            return PhoneType.Pixel4;

                        case "px4xl_new":
                            return PhoneType.Pixel4XL;

                        case "s9_adr10_new":
                            return PhoneType.SamsungS9;

                        case "a1_adr10_new":
                            return PhoneType.XiaoMiA1New;

                        case "s9_rom_px12_new":
                            return PhoneType.SamsungS9New;

                        default:
                            return PhoneType.Unknow;
                    }
                }

                if (deviceId.Length == 12)
                {
                    string text4 = ADBService.runCMD("shell cat /system/etc/security/otacerts.zip", deviceId);

                    if (!string.IsNullOrEmpty(text4) && text4.Contains("tissot-certs22/releasekey.x509.pem"))
                    {
                        return PhoneType.XiaoMiA1;
                    }
                }
            }

            if (status == DeviceStatus.Recovery)
            {
                ADBService.RunCMDNoReturn("shell twrp mount /system", deviceId, 5000);
                ADBService.RunCMDNoReturn("shell mount -o remount,rw \"/system_root\"", deviceId, 5000);

                string typeFromProp = ADBService.GetTypeFromProp(
                    ADBService.runCMD("shell cat /system_root/system/etc/prop.default", deviceId)
                );

                if (string.IsNullOrEmpty(typeFromProp))
                {
                    typeFromProp = ADBService.GetTypeFromProp(
                        ADBService.runCMD("shell cat /system/build.prop", deviceId)
                    );
                }

                if (!string.IsNullOrEmpty(typeFromProp))
                {
                    switch (typeFromProp)
                    {
                        case "s7":
                            return PhoneType.SamsungS7;

                        case "a1":
                            return PhoneType.XiaoMiA1;

                        case "px3_new":
                            return PhoneType.Pixel3;

                        case "px3a_new":
                            return PhoneType.Pixel3a;

                        case "px3axl_new":
                            return PhoneType.Pixel3aXL;

                        case "px3xl_new":
                            return PhoneType.Pixel3XL;

                        case "px4_new":
                            return PhoneType.Pixel4;

                        case "px4xl_new":
                            return PhoneType.Pixel4XL;

                        case "s9_adr10_new":
                            return PhoneType.SamsungS9;

                        case "a1_adr10_new":
                            return PhoneType.XiaoMiA1New;

                        case "s9_rom_px12_new":
                            return PhoneType.SamsungS9New;

                        default:
                            return PhoneType.Unknow;
                    }
                }

                if (deviceId.Length == 12)
                {
                    string text7 = ADBService.runCMD("shell cat /system/system/etc/security/otacerts.zip", deviceId);

                    if (!string.IsNullOrEmpty(text7) && text7.Contains("tissot-certs22/releasekey.x509.pem"))
                    {
                        return PhoneType.XiaoMiA1;
                    }
                }
            }

            return PhoneType.Unknow;
        }

        public static PhoneType GetPhoneTypeV2(string deviceId, DeviceStatus status)
        {
            string text = ADBService.runCMD("shell cat system/fonts/NotoSerifNyiakengPuachueAzu-VF.ttf", deviceId)
                .Replace("\n", string.Empty)
                .Replace("\r", string.Empty);

            if (string.IsNullOrEmpty(text) && deviceId.Length == 12)
            {
                return ADBService.GetPhoneTypeForA110(deviceId, status);
            }

            switch (text)
            {
                case "fonts.type=3a11":
                    return PhoneType.Pixel3a;

                case "fonts.type=411":
                    return PhoneType.Pixel4;

                case "fonts.type=3axl11":
                    return PhoneType.Pixel3aXL;

                case "fonts.type=3xl11":
                    return PhoneType.Pixel3XL;

                case "fonts.type=311":
                    return PhoneType.Pixel3;

                case "fonts.type=a110":
                    return PhoneType.XiaoMiA1New;

                case "fonts.type=4xl11":
                    return PhoneType.Pixel4XL;

                case "fonts.type=a19":
                    return PhoneType.XiaoMiA1;

                case "fonts.type=s910":
                    return PhoneType.SamsungS9;

                case "fonts.type=ss912":
                    return PhoneType.SamsungS9New;

                default:
                    return PhoneType.Unknow;
            }
        }

        public static PhoneType GetPhoneTypeForA110(string deviceId, DeviceStatus status)
        {
            if (status == DeviceStatus.Online)
            {
                string text = ADBService.runCMD("shell getprop dev.cpidng.type", deviceId)
                    .Replace("\n", string.Empty)
                    .Replace("\r", string.Empty);

                if (!string.IsNullOrEmpty(text) && text.Equals("a1_adr10_new"))
                {
                    return PhoneType.XiaoMiA1New;
                }
            }

            if (status == DeviceStatus.Recovery)
            {
                ADBService.RunCMDNoReturn("shell twrp mount /system", deviceId, 5000);

                string typeFromProp = ADBService.GetTypeFromProp(
                    ADBService.runCMD("shell cat /system_root/default.prop", deviceId)
                );

                if (!string.IsNullOrEmpty(typeFromProp) && typeFromProp.Equals("a1_adr10_new"))
                {
                    return PhoneType.XiaoMiA1New;
                }
            }

            return PhoneType.Unknow;
        }

        // Token: 0x0600009D RID: 157 RVA: 0x0000A6A4 File Offset: 0x000088A4
        private static string GetTypeFromProp(string props)
        {
            string[] array = props.Split(new char[]
            {
                '\n'
            });
            bool flag = array != null && array.Length != 0;
            if (flag)
            {
                string[] array2 = array;
                foreach (string text in array2)
                {
                    bool flag2 = text.StartsWith("dev.cpidng.type");
                    if (flag2)
                    {
                        return text.Split(new char[]
                        {
                            '='
                        })[1].Trim();
                    }
                }
            }
            return string.Empty;
        }

        // Token: 0x0600009E RID: 158 RVA: 0x0000A730 File Offset: 0x00008930
        public static int GetOriginOS(PhoneType phoneType)
        {
            int result;
            switch (phoneType)
            {
                case PhoneType.XiaoMiA1:
                    result = 9;
                    break;
                case PhoneType.SamsungS7:
                case PhoneType.Pixel3a:
                case PhoneType.Pixel3aXL:
                case PhoneType.Pixel3:
                case PhoneType.Pixel3XL:
                case PhoneType.Pixel4:
                case PhoneType.Pixel4XL:
                    result = 11;
                    break;
                case PhoneType.SamsungS9:
                case PhoneType.XiaoMiA1New:
                    result = 10;
                    break;
                case PhoneType.SamsungS9New:
                    result = 12;
                    break;
                default:
                    result = 0;
                    break;
            }
            return result;
        }

        // Token: 0x0600009F RID: 159 RVA: 0x0000A794 File Offset: 0x00008994
        public static string GetPassSafetyNetStr(PhoneType phoneType)
        {
            string result;
            switch (phoneType)
            {
                case PhoneType.XiaoMiA1:
                case PhoneType.XiaoMiA1New:
                    result = "a19";
                    break;
                default:
                    result = string.Empty;
                    break;
                case PhoneType.SamsungS9:
                    result = "s910";
                    break;
                case PhoneType.Pixel3a:
                case PhoneType.Pixel3aXL:
                case PhoneType.Pixel3:
                case PhoneType.Pixel3XL:
                case PhoneType.Pixel4:
                case PhoneType.Pixel4XL:
                    result = string.Empty;
                    break;
                case PhoneType.SamsungS9New:
                    result = "s912";
                    break;
            }
            return result;
        }

        // Token: 0x060000A0 RID: 160 RVA: 0x0000A808 File Offset: 0x00008A08
        private static string GetDecryptInfoFromMiInfo(string path, string deviceId)
        {
            string result;
            try
            {
                string text = ADBService.runCMD(" shell cat " + path, deviceId);
                bool flag = string.IsNullOrEmpty(text);
                if (flag)
                {
                    result = string.Empty;
                }
                else
                {
                    result = AESService.Decrypt(text);
                }
            }
            catch (Exception)
            {
                result = string.Empty;
            }
            return result;
        }

        // Token: 0x060000A1 RID: 161 RVA: 0x0000A860 File Offset: 0x00008A60
        public static DeviceModel GetDeviceModelFromMiInfoFolder(string deviceId)
        {
            DeviceModel deviceModel = new DeviceModel();
            DeviceModel deviceModel2 = deviceModel;
            deviceModel.SerialNo = deviceId;
            deviceModel2.DeviceId = deviceId;
            string text = ADBService.FindMiInfoFolder(deviceId);
            bool flag = !string.IsNullOrEmpty(text) && ADBService.isPathExists(deviceId, text);
            DeviceModel result;
            if (flag)
            {
                try
                {
                    deviceModel.PhoneMacAddress = ADBService.GetDecryptInfoFromMiInfo(text + "/mac_address", deviceId);
                    deviceModel.WifiMacAddress = ADBService.GetDecryptInfoFromMiInfo(text + "/wifi_mac_address", deviceId);
                    deviceModel.BSSID = ADBService.GetDecryptInfoFromMiInfo(text + "/bssid", deviceId);
                    deviceModel.WifiSSID = ADBService.GetDecryptInfoFromMiInfo(text + "/ssid", deviceId);
                    deviceModel.AndroidId = ADBService.GetDecryptInfoFromMiInfo(text + "/android_id", deviceId);
                    deviceModel.Imei = ADBService.GetDecryptInfoFromMiInfo(text + "/imei0", deviceId);
                    deviceModel.Imei1 = ADBService.GetDecryptInfoFromMiInfo(text + "/imei1", deviceId);
                    deviceModel.BuildDescription = ADBService.GetDecryptInfoFromMiInfo(text + "/description", deviceId);
                    deviceModel.Bootloader = ADBService.GetDecryptInfoFromMiInfo(text + "/bootloader", deviceId);
                    deviceModel.Model = ADBService.GetDecryptInfoFromMiInfo(text + "/model", deviceId);
                    deviceModel.Manufacturer = ADBService.GetDecryptInfoFromMiInfo(text + "/manufacturer", deviceId);
                    deviceModel.Brand = ADBService.GetDecryptInfoFromMiInfo(text + "/brand", deviceId);
                    deviceModel.Hardware = ADBService.GetDecryptInfoFromMiInfo(text + "/hardware", deviceId);
                    deviceModel.Baseband = ADBService.GetDecryptInfoFromMiInfo(text + "/baseband", deviceId);
                    deviceModel.Platform = ADBService.GetDecryptInfoFromMiInfo(text + "/platform", deviceId);
                    deviceModel.BuildIncremental = ADBService.GetDecryptInfoFromMiInfo(text + "/incremental", deviceId);
                    deviceModel.Board = ADBService.GetDecryptInfoFromMiInfo(text + "/board", deviceId);
                    deviceModel.Product = ADBService.GetDecryptInfoFromMiInfo(text + "/product", deviceId);
                    deviceModel.Code = ADBService.GetDecryptInfoFromMiInfo(text + "/code", deviceId);
                    deviceModel.BuildDate = ADBService.GetDecryptInfoFromMiInfo(text + "/date", deviceId);
                    deviceModel.BuildDateUtc = ADBService.GetDecryptInfoFromMiInfo(text + "/date_utc", deviceId);
                    deviceModel.BuildDisplayId = ADBService.GetDecryptInfoFromMiInfo(text + "/display_id", deviceId);
                    deviceModel.Fingerprint = ADBService.GetDecryptInfoFromMiInfo(text + "/fingerprint", deviceId);
                    deviceModel.BuildId = ADBService.GetDecryptInfoFromMiInfo(text + "/build_id", deviceId);
                    deviceModel.Release = ADBService.GetDecryptInfoFromMiInfo(text + "/release", deviceId);
                    deviceModel.SecurityPath = ADBService.GetDecryptInfoFromMiInfo(text + "/security_patch", deviceId);
                    deviceModel.BuildFlavor = ADBService.GetDecryptInfoFromMiInfo(text + "/build_flavor", deviceId);
                    deviceModel.BuildHost = ADBService.GetDecryptInfoFromMiInfo(text + "/build_host", deviceId);
                    deviceModel.SimPhoneNumber = ADBService.GetDecryptInfoFromMiInfo(text + "/phone_number", deviceId);
                    deviceModel.IMSI = ADBService.GetDecryptInfoFromMiInfo(text + "/imsi", deviceId);
                    deviceModel.ICCID = ADBService.GetDecryptInfoFromMiInfo(text + "/iccid", deviceId);
                    deviceModel.SimOperatorName = ADBService.GetDecryptInfoFromMiInfo(text + "/network_name", deviceId);
                    deviceModel.SimOperatorCountry = ADBService.GetDecryptInfoFromMiInfo(text + "/network_country", deviceId);
                    deviceModel.SimOperatorNumeric = ADBService.GetDecryptInfoFromMiInfo(text + "/network_numeric", deviceId);
                    deviceModel.Latitude = ADBService.GetDecryptInfoFromMiInfo(text + "/latitude", deviceId);
                    deviceModel.Longitude = ADBService.GetDecryptInfoFromMiInfo(text + "/longitude", deviceId);
                    deviceModel.Timezone = ADBService.GetDecryptInfoFromMiInfo(text + "/timezone", deviceId);
                }
                catch (Exception)
                {
                }
                result = deviceModel;
            }
            else
            {
                result = null;
            }
            return result;
        }

        // Token: 0x060000A2 RID: 162 RVA: 0x0000AC50 File Offset: 0x00008E50
        private static void DeleteSecurityPatch(string deviceId)
        {
            string text = ADBService.FindMiInfoFolder(deviceId);
            bool flag = !string.IsNullOrEmpty(text) && ADBService.isPathExists(deviceId, text);
            if (flag)
            {
                string source = text + "/security_patch";
                string source2 = text + "/security_patch_test";
                ADBService.RemoveFile(source, deviceId);
                ADBService.RemoveFile(source2, deviceId);
            }
        }

        // Token: 0x060000A3 RID: 163 RVA: 0x0000ACA8 File Offset: 0x00008EA8
        public static bool isPathExists(string deviceId, string path)
        {
            string text = ADBService.runCMD("shell ls " + path, deviceId);
            return !string.IsNullOrEmpty(text) && !text.Contains("No such file or directory");
        }

        // Token: 0x060000A4 RID: 164 RVA: 0x0000ACF0 File Offset: 0x00008EF0
        public static void DisableWifi(bool forceDisabled, bool enbaledOnBooted, string deviceId)
        {
            if (forceDisabled)
            {
                ADBService.RunCMDNoReturn("shell svc wifi disable", deviceId, 5000);
            }
            if (enbaledOnBooted)
            {
                ADBService.RunCMDNoReturn("shell settings put global wifi_on 1", deviceId, 5000);
            }
            else
            {
                ADBService.RunCMDNoReturn("shell settings put global wifi_on 0", deviceId, 5000);
            }
            Thread.Sleep(1000);
        }

        // Token: 0x060000A5 RID: 165 RVA: 0x0000AD4E File Offset: 0x00008F4E
        public static void SetWifiState(bool enable, string deviceId)
        {
            ADBService.RunCMDNoReturn("shell svc wifi " + (enable ? "enable" : "disable"), deviceId, 5000);
            Thread.Sleep(1000);
        }

        // Token: 0x060000A6 RID: 166 RVA: 0x0000AD84 File Offset: 0x00008F84
        public static string CheckWifiState(string deviceId)
        {
            string result = "enabled";
            bool flag = ADBService.runCMD("shell \"dumpsys wifi | grep 'Wi-Fi is'\"", deviceId).Contains("Wi-Fi is disabled");
            if (flag)
            {
                result = "disabled";
            }
            return result;
        }

        // Token: 0x060000A7 RID: 167 RVA: 0x0000ADC0 File Offset: 0x00008FC0
        public static bool IsDeviceConnected(string deviceId)
        {
            bool flag = false;
            bool result;
            try
            {
                result = ADBService.getAllSerials().Any((DeviceModel x) => x.DeviceId.Equals(deviceId));
            }
            catch
            {
                result = flag;
            }
            return result;
        }

        // Token: 0x060000A8 RID: 168 RVA: 0x0000AE10 File Offset: 0x00009010
        private static uint CheckMiInfoFolderExists(string deviceId)
        {
            bool flag = ADBService.isPathExists(deviceId, "/system/etc/mi_info");
            uint result;
            if (flag)
            {
                result = 1U;
            }
            else
            {
                bool flag2 = ADBService.isPathExists(deviceId, "/system_root/system/etc/mi_info");
                if (flag2)
                {
                    result = 1U;
                }
                else
                {
                    result = 0U;
                }
            }
            return result;
        }

        // Token: 0x060000A9 RID: 169 RVA: 0x0000AE4C File Offset: 0x0000904C
        public static string FindMiInfoFolder(string deviceId)
        {
            bool flag = ADBService.isPathExists(deviceId, "/system/etc/mi_info");
            string result;
            if (flag)
            {
                result = "/system/etc/mi_info";
            }
            else
            {
                bool flag2 = ADBService.isPathExists(deviceId, "/system/system/etc/mi_info");
                if (flag2)
                {
                    result = "/system/system/etc/mi_info";
                }
                else
                {
                    bool flag3 = ADBService.isPathExists(deviceId, "/system_root/system/etc/mi_info");
                    if (flag3)
                    {
                        result = "/system_root/system/etc/mi_info";
                    }
                    else
                    {
                        bool flag4 = ADBService.isPathExists(deviceId, "/data/mi_info");
                        if (flag4)
                        {
                            result = "/data/mi_info";
                        }
                        else
                        {
                            result = string.Empty;
                        }
                    }
                }
            }
            return result;
        }

        // Token: 0x060000AA RID: 170 RVA: 0x0000AEC8 File Offset: 0x000090C8
        public static string GetProxyManual(string deviceId)
        {
            string result;
            try
            {
                string[] array = ADBService.runCMD("shell \"logcat -d | grep Wifi\"", deviceId).Split(new string[]
                {
                    "\n",
                    "\r\n"
                }, StringSplitOptions.RemoveEmptyEntries);
                List<string> list = new List<string>();
                string[] array2 = array;
                foreach (string text in array2)
                {
                    bool flag = text.Contains("Proxy settings:");
                    if (flag)
                    {
                        list.Add(text);
                    }
                }
                bool flag2 = list.Count != 0 && list.Last<string>().Contains("STATIC");
                if (flag2)
                {
                    List<string> list2 = new List<string>();
                    array2 = array;
                    foreach (string text2 in array2)
                    {
                        bool flag3 = text2.Contains("HTTP proxy:");
                        if (flag3)
                        {
                            list2.Add(text2);
                        }
                    }
                    bool flag4 = string.IsNullOrEmpty(list2.Last<string>());
                    if (flag4)
                    {
                        result = string.Empty;
                    }
                    else
                    {
                        string text3 = list2.Last<string>();
                        int length = text3.Length;
                        int num = text3.LastIndexOf("[");
                        string text4 = text3.Substring(num + 1, text3.LastIndexOf("]") - num - 1);
                        string text5 = text3.Substring(text3.LastIndexOf("]") + 1).Split(new char[]
                        {
                            ' ',
                            '\t'
                        }, StringSplitOptions.RemoveEmptyEntries)[0];
                        bool flag5 = !string.IsNullOrEmpty(text4) && !string.IsNullOrEmpty(text5);
                        if (flag5)
                        {
                            result = text4 + ":" + text5;
                        }
                        else
                        {
                            result = string.Empty;
                        }
                    }
                }
                else
                {
                    result = string.Empty;
                }
            }
            catch (Exception)
            {
                result = string.Empty;
            }
            return result;
        }

        // Token: 0x060000AB RID: 171 RVA: 0x0000B0A4 File Offset: 0x000092A4
        public static string GetWifiProxyManual(string deviceId)
        {
            try
            {
                string text = ADBService.runCMD("shell \"dumpsys wifi | grep HttpProxy\"", deviceId).Replace("\r\n", string.Empty);
                bool flag = !string.IsNullOrEmpty(text) && text.Contains("HttpProxy:");
                if (flag)
                {
                    Regex regex = new Regex("\\[(.)+\\]");
                    Regex regex2 = new Regex("\\d+");
                    int num = text.IndexOf("HttpProxy:");
                    bool flag2 = num >= 0;
                    if (flag2)
                    {
                        string text2 = regex.Match(text.Substring(num + 10)).Value.Replace("[", string.Empty).Replace("]", string.Empty);
                        string value = regex2.Match(text.Substring(text.IndexOf(text2) + text2.Length + 1)).Value;
                        bool flag3 = !string.IsNullOrEmpty(text2) && !string.IsNullOrEmpty(value);
                        if (flag3)
                        {
                            return string.Join(":", new string[]
                            {
                                text2,
                                value
                            });
                        }
                    }
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        // Token: 0x060000AC RID: 172 RVA: 0x0000B1E8 File Offset: 0x000093E8
        public static string GetCurrentProxyConfig(string deviceId)
        {
            string text = ADBService.GetSetting("http_proxy", deviceId);
            bool flag = string.IsNullOrEmpty(text) || text.Equals(":0");
            if (flag)
            {
                text = ADBService.GetWifiProxyManual(deviceId);
            }
            return text;
        }

        // Token: 0x060000AD RID: 173 RVA: 0x0000B22C File Offset: 0x0000942C
        public static ProxyResponseModel GetDevicePublicIP(string deviceSerial, string proxy = "")
        {
            ProxyResponseModel result;
            try
            {
                string[] array = new string[]
                {
                    "http://ifconfig.io/ip",
                    "https://api64.ipify.org",
                    "http://v4v6.ipv6-test.com/api/myip.php"
                };
                string str = "";
                string text = "";
                int i = 0;
                bool flag = !string.IsNullOrEmpty(proxy);
                if (flag)
                {
                    str = "--proxy http://" + proxy;
                }
                while (i < array.Length)
                {
                    bool flag2 = !string.IsNullOrEmpty(text);
                    if (flag2)
                    {
                        break;
                    }
                    try
                    {
                        string text2 = ADBService.runCMD("shell curl -s -S " + str + " " + array[i], deviceSerial).Replace("\r\n", string.Empty);
                        IPAddress ipaddress;
                        bool flag3 = IPAddress.TryParse(text2, out ipaddress);
                        if (flag3)
                        {
                            text = text2;
                            break;
                        }
                    }
                    catch
                    {
                    }
                    i++;
                }
                bool flag4 = !string.IsNullOrEmpty(text);
                if (flag4)
                {
                    using (WebConnection webConnection = new WebConnection())
                    {
                        webConnection.Timeout = 15;
                        return JsonService<ProxyResponseModel>.TextToJsonObject(webConnection.DownloadString("http://pro.ip-api.com/json/" + text + "?key=IwWimzV1FTxXk3v"));
                    }
                }
                result = null;
            }
            catch
            {
                result = null;
            }
            return result;
        }

        // Token: 0x060000AE RID: 174 RVA: 0x0000B3A0 File Offset: 0x000095A0
        public static void OnOffScreen(string deviceId)
        {
            ADBService.RunCMDNoReturn("shell input keyevent KEYCODE_POWER", deviceId, 5000);
        }

        // Token: 0x060000AF RID: 175 RVA: 0x0000B3B4 File Offset: 0x000095B4
        public static int GetBatterLevel(string deviceId)
        {
            int result;
            try
            {
                int num = 0;
                string text = ADBService.runCMD("shell \"dumpsys battery | grep level\"", deviceId);
                bool flag = text.Contains("level:");
                if (flag)
                {
                    num = Convert.ToInt32(text.Split(new char[]
                    {
                        ':'
                    })[1].Trim());
                }
                result = num;
            }
            catch
            {
                result = 0;
            }
            return result;
        }

        // Token: 0x060000B0 RID: 176 RVA: 0x0000B41C File Offset: 0x0000961C
        public static void openPackage(string package, string deviceSerial)
        {
            ADBService.RunCMDNoReturn("shell \"monkey -p " + package + " -c android.intent.category.LAUNCHER 1\"", deviceSerial, 5000);
        }

        // Token: 0x060000B1 RID: 177 RVA: 0x0000B43B File Offset: 0x0000963B
        public static void forceStopPackage(string package, string deviceSerial)
        {
            ADBService.RunCMDNoReturn("shell \"am force-stop " + package + "\"", deviceSerial, 5000);
        }

        // Token: 0x060000B2 RID: 178 RVA: 0x0000B45A File Offset: 0x0000965A
        public static void openClassName(string className, string deviceId)
        {
            ADBService.RunCMDNoReturn("shell am start -a " + className, deviceId, 5000);
        }

        // Token: 0x060000B3 RID: 179 RVA: 0x0000B474 File Offset: 0x00009674
        public static void inputSwipeEvent(int x1, int y1, int x2, int y2, int speed, string deviceSerial)
        {
            ADBService.RunCMDNoReturn(string.Format("shell input swipe {0} {1} {2} {3} {4}", new object[]
            {
                x1,
                y1,
                x2,
                y2,
                speed
            }), deviceSerial, 5000);
        }

        // Token: 0x060000B4 RID: 180 RVA: 0x0000B4CD File Offset: 0x000096CD
        public static void inputTapEvent(int x, int y, string deviceSerial)
        {
            ADBService.RunCMDNoReturn(string.Format("shell input tap {0} {1}", x, y), deviceSerial, 5000);
        }

        // Token: 0x060000B5 RID: 181 RVA: 0x0000B4F2 File Offset: 0x000096F2
        public static void inputKeyEvent(string code, string deviceSerial)
        {
            ADBService.RunCMDNoReturn("shell input keyevent " + code.ToUpper(), deviceSerial, 5000);
        }

        // Token: 0x060000B6 RID: 182 RVA: 0x0000B514 File Offset: 0x00009714
        public static void inputTextEvent(string inputText, string deviceSerial, int delay = 0)
        {
            ADBService.runCMD("shell ime set com.android.inputmethod.latin/.LatinIME", deviceSerial);
            Thread.Sleep(100);
            bool flag = delay == 0;
            if (flag)
            {
                ADBService.RunCMDNoReturn("shell \"input text '" + inputText + "'\"", deviceSerial, 5000);
            }
            else
            {
                for (int i = 0; i < inputText.Length; i++)
                {
                    ADBService.RunCMDNoReturn("shell \"input text '" + inputText[i].ToString() + "'\"", deviceSerial, 5000);
                    Thread.Sleep(delay);
                }
            }
        }

        // Token: 0x060000B7 RID: 183 RVA: 0x0000B5A8 File Offset: 0x000097A8
        public static void inputUnicodeTextEvent(string inputText, string deviceSerial, int delay = 0)
        {
            ADBService.runCMD("shell ime set com.android.adbkeyboard/.AdbIME", deviceSerial);
            Thread.Sleep(100);
            bool flag = delay == 0;
            if (flag)
            {
                ADBService.runCMD("shell \"am broadcast -a ADB_INPUT_B64 --es msg `echo -n '" + inputText + "' | base64`\"", deviceSerial);
            }
            else
            {
                for (int i = 0; i < inputText.Length; i++)
                {
                    ADBService.runCMD(string.Format("shell \"am broadcast -a ADB_INPUT_B64 --es msg `echo -n '{0}' | base64`\"", inputText[i]), deviceSerial);
                    Thread.Sleep(delay);
                }
            }
            string text = ADBService.runCMD("shell ime set com.vng.inputmethod.labankey/.LatinIME", deviceSerial);
            bool flag2 = string.IsNullOrEmpty(text) || text.Contains("cannot be selected for user");
            if (flag2)
            {
                ADBService.runCMD("shell ime set com.android.inputmethod.latin/.LatinIME", deviceSerial);
            }
        }

        // Token: 0x060000B8 RID: 184 RVA: 0x0000B660 File Offset: 0x00009860
        public static bool checkUIDumpSuccess(string deviceIP)
        {
            return ADBService.runCMD("shell uiautomator dump -x", deviceIP).Contains("dumped to");
        }

        // Token: 0x060000B9 RID: 185 RVA: 0x0000B688 File Offset: 0x00009888
        public static string readFromFile(string path, string deviceSerial)
        {
            return ADBService.runCMD("shell \"cat " + path + "\"", deviceSerial);
        }

        // Token: 0x060000BA RID: 186 RVA: 0x0000B6B0 File Offset: 0x000098B0
        public static string curl(string sites, string deviceId, string method = "", string header = "")
        {
            bool flag = !string.IsNullOrEmpty(header);
            if (flag)
            {
                header = "-H '" + header + "'";
            }
            bool flag2 = !string.IsNullOrEmpty(method);
            if (flag2)
            {
                method = "-X " + method;
            }
            return ADBService.runCMD(string.Concat(new string[]
            {
                "shell \"curl -s -S ",
                method,
                " '",
                sites,
                "' ",
                header,
                "\""
            }), deviceId);
        }

        // Token: 0x060000BB RID: 187 RVA: 0x0000B73C File Offset: 0x0000993C
        public static void inputTrackBallPress(string deviceId)
        {
            ADBService.RunCMDNoReturn("shell input trackball press", deviceId, 5000);
        }

        // Token: 0x060000BC RID: 188 RVA: 0x0000B750 File Offset: 0x00009950
        public static void inputRollEvent(int dx, int dy, string deviceIP)
        {
            ADBService.RunCMDNoReturn(string.Format("shell input roll {0} {1}", dx, dy), deviceIP, 5000);
        }

        // Token: 0x060000BD RID: 189 RVA: 0x0000B775 File Offset: 0x00009975
        public static void inputPressEvent(string deviceIP)
        {
            ADBService.RunCMDNoReturn("shell input press", deviceIP, 5000);
        }

        // Token: 0x060000BE RID: 190 RVA: 0x0000B789 File Offset: 0x00009989
        public static void inputCharEvent(char text, string deviceSerial)
        {
            ADBService.RunCMDNoReturn(string.Format("shell \"input text '{0}'\"", text), deviceSerial, 5000);
        }

        // Token: 0x060000BF RID: 191 RVA: 0x0000B7A8 File Offset: 0x000099A8
        public static void enablePackage(string package, bool isEnabled, string deviceId)
        {
            if (isEnabled)
            {
                ADBService.RunCMDNoReturn("shell pm enable " + package, deviceId, 5000);
            }
            else
            {
                ADBService.RunCMDNoReturn("shell pm disable-user " + package, deviceId, 5000);
            }
        }

        // Token: 0x060000C0 RID: 192 RVA: 0x0000B7EF File Offset: 0x000099EF
        public static void resetSEContext(string path, string deviceId)
        {
            ADBService.RunCMDNoReturn("shell restorecon -Rv " + path, deviceId, 5000);
        }

        // Token: 0x060000C1 RID: 193 RVA: 0x0000B80C File Offset: 0x00009A0C
        public static void updateSettingsInTWRP(string deviceId, bool isOnWifi, string device_name, string android_id, int screenLock = 1)
        {
            ADBService.CreateTempFolder(deviceId);
            string text = "/data/system/users/0/settings_global.xml";
            string text2 = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), deviceId, "settings_global.xml");
            try
            {
                ADBService.pullOrPushFile(FileTransferAction.PULL, text, text2, deviceId);
                XmlService.editSettingsValue(text2, "wifi_on", "value", isOnWifi ? "1" : "0");
                XmlService.editSettingsValue(text2, "wifi_on", "package", "android");
                bool flag = !string.IsNullOrEmpty(device_name);
                if (flag)
                {
                    XmlService.editSettingsValue(text2, "device_name", "value", device_name);
                    XmlService.editSettingsValue(text2, "device_name", "defaultValue", device_name);
                    XmlService.editSettingsValue(text2, "device_name", "package", "android");
                }
                ADBService.pullOrPushFile(FileTransferAction.PUSH, text2, text, deviceId);
                File.Delete(text2);
            }
            catch
            {
            }
            string text3 = "/data/system/users/0/settings_secure.xml";
            string text4 = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), deviceId, "settings_secure.xml");
            try
            {
                ADBService.pullOrPushFile(FileTransferAction.PULL, text3, text4, deviceId);
                bool flag2 = !string.IsNullOrEmpty(android_id);
                if (flag2)
                {
                    XmlService.editSettingsValue(text4, "android_id", "value", android_id);
                    XmlService.editSettingsValue(text4, "android_id", "defaultValue", android_id);
                    XmlService.editSettingsValue(text4, "android_id", "package", "android");
                }
                XmlService.editSettingsValue(text4, "lockscreen.disabled", "value", screenLock.ToString());
                XmlService.editSettingsValue(text4, "lockscreen.disabled", "defaultValue", screenLock.ToString());
                XmlService.editSettingsValue(text4, "lockscreen.disabled", "package", "android");
                ADBService.pullOrPushFile(FileTransferAction.PUSH, text4, text3, deviceId);
                File.Delete(text4);
            }
            catch
            {
            }
        }

        // Token: 0x060000C2 RID: 194 RVA: 0x0000B9DC File Offset: 0x00009BDC
        public static void autoLoginGmailAction(DeviceModel device, string action)
        {
            if (!(action == "aaa"))
            {
                if (!(action == "tap_to_skip_add_phone_number"))
                {
                    if (!(action == "tap_to_ignore_backup_and_sync"))
                    {
                        if (!(action == "tap_to_agree_or_accept"))
                        {
                            if (!(action == "tap_to_agree_terms_services"))
                            {
                                if (action == "tap_to_input_gmail_login")
                                {
                                    switch (device.PhoneType)
                                    {
                                        case PhoneType.XiaoMiA1:
                                            ADBService.inputTapEvent(500, 730, device.DeviceId);
                                            break;
                                        case PhoneType.SamsungS7:
                                            ADBService.inputTapEvent(500, 850, device.DeviceId);
                                            break;
                                        case PhoneType.SamsungS9:
                                            ADBService.inputTapEvent(500, 880, device.DeviceId);
                                            break;
                                        case PhoneType.Pixel3a:
                                            ADBService.inputTapEvent(500, 735, device.DeviceId);
                                            break;
                                        case PhoneType.Pixel3aXL:
                                            ADBService.inputTapEvent(500, 610, device.DeviceId);
                                            break;
                                    }
                                }
                            }
                            else
                            {
                                switch (device.PhoneType)
                                {
                                    case PhoneType.XiaoMiA1:
                                        ADBService.inputTapEvent(865, 1765, device.DeviceId);
                                        break;
                                    case PhoneType.SamsungS7:
                                        ADBService.inputTapEvent(1200, 2400, device.DeviceId);
                                        break;
                                    case PhoneType.SamsungS9:
                                        ADBService.inputTapEvent(1160, 2100, device.DeviceId);
                                        ADBService.inputTapEvent(1160, 1800, device.DeviceId);
                                        break;
                                    case PhoneType.Pixel3a:
                                        ADBService.inputTapEvent(850, 1650, device.DeviceId);
                                        ADBService.inputTapEvent(850, 1430, device.DeviceId);
                                        break;
                                    case PhoneType.Pixel3aXL:
                                        ADBService.inputTapEvent(910, 1450, device.DeviceId);
                                        ADBService.inputTapEvent(910, 1250, device.DeviceId);
                                        break;
                                }
                            }
                        }
                        else
                        {
                            switch (device.PhoneType)
                            {
                                case PhoneType.XiaoMiA1:
                                    ADBService.inputTapEvent(880, 1810, device.DeviceId);
                                    break;
                                case PhoneType.SamsungS7:
                                    ADBService.inputTapEvent(1200, 2440, device.DeviceId);
                                    break;
                                case PhoneType.SamsungS9:
                                    ADBService.inputTapEvent(1200, 2665, device.DeviceId);
                                    break;
                                case PhoneType.Pixel3a:
                                    ADBService.inputTapEvent(850, 1985, device.DeviceId);
                                    break;
                                case PhoneType.Pixel3aXL:
                                    ADBService.inputTapEvent(930, 1950, device.DeviceId);
                                    break;
                            }
                        }
                    }
                    else
                    {
                        switch (device.PhoneType)
                        {
                            case PhoneType.XiaoMiA1:
                                ADBService.inputTapEvent(200, 1785, device.DeviceId);
                                break;
                            case PhoneType.SamsungS7:
                                ADBService.inputTapEvent(270, 2385, device.DeviceId);
                                ADBService.inputTapEvent(270, 2400, device.DeviceId);
                                ADBService.inputTapEvent(270, 2420, device.DeviceId);
                                break;
                            case PhoneType.SamsungS9:
                                ADBService.inputTapEvent(270, 2670, device.DeviceId);
                                ADBService.inputTapEvent(270, 2665, device.DeviceId);
                                ADBService.inputTapEvent(270, 2660, device.DeviceId);
                                break;
                            case PhoneType.Pixel3a:
                                ADBService.inputTapEvent(0, 0, device.DeviceId);
                                break;
                            case PhoneType.Pixel3aXL:
                                ADBService.inputTapEvent(0, 0, device.DeviceId);
                                break;
                        }
                    }
                }
                else
                {
                    switch (device.PhoneType)
                    {
                        case PhoneType.XiaoMiA1:
                            ADBService.inputTapEvent(120, 1800, device.DeviceId);
                            break;
                        case PhoneType.SamsungS7:
                            ADBService.inputTapEvent(150, 2420, device.DeviceId);
                            ADBService.inputTapEvent(150, 2410, device.DeviceId);
                            break;
                        case PhoneType.SamsungS9:
                            ADBService.inputTapEvent(150, 2650, device.DeviceId);
                            break;
                        case PhoneType.Pixel3a:
                            ADBService.inputTapEvent(0, 0, device.DeviceId);
                            break;
                        case PhoneType.Pixel3aXL:
                            ADBService.inputTapEvent(0, 0, device.DeviceId);
                            break;
                    }
                }
            }
            else
            {
                switch (device.PhoneType)
                {
                    case PhoneType.SamsungS9:
                        ADBService.inputTapEvent(500, 880, device.DeviceId);
                        break;
                    case PhoneType.Pixel3a:
                        ADBService.inputTapEvent(0, 0, device.DeviceId);
                        break;
                    case PhoneType.Pixel3aXL:
                        ADBService.inputTapEvent(0, 0, device.DeviceId);
                        break;
                }
            }
        }


        public static string Shell(string deviceId, string command, int timeout = 5000)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new Exception("Thiếu deviceId");
            }

            if (string.IsNullOrWhiteSpace(command))
            {
                return string.Empty;
            }

            return ADBService.runCMD("shell " + command, deviceId);
        }

        public static void ShellNoReturn(string deviceId, string command, int timeout = 5000)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new Exception("Thiếu deviceId");
            }

            if (string.IsNullOrWhiteSpace(command))
            {
                return;
            }

            ADBService.RunCMDNoReturn("shell " + command, deviceId, timeout);
        }

        public static void StartApp(string deviceId, string packageName, string? activityName = null)
        {
            if (string.IsNullOrWhiteSpace(packageName))
            {
                throw new Exception("Thiếu packageName");
            }

            if (!string.IsNullOrWhiteSpace(activityName))
            {
                ADBService.RunCMDNoReturn(
                    $"shell am start -n {packageName}/{activityName}",
                    deviceId,
                    5000
                );

                return;
            }

            ADBService.RunCMDNoReturn(
                $"shell monkey -p {packageName} -c android.intent.category.LAUNCHER 1",
                deviceId,
                5000
            );
        }

        public static void ForceStopApp(string deviceId, string packageName)
        {
            if (string.IsNullOrWhiteSpace(packageName))
            {
                return;
            }

            ADBService.RunCMDNoReturn($"shell am force-stop {packageName}", deviceId, 5000);
        }

        public static void Tap(string deviceId, int x, int y)
        {
            ADBService.RunCMDNoReturn($"shell input tap {x} {y}", deviceId, 5000);
        }

        public static void Swipe(string deviceId, int x1, int y1, int x2, int y2, int duration = 400)
        {
            if (duration <= 0)
            {
                duration = 400;
            }

            ADBService.RunCMDNoReturn(
                $"shell input swipe {x1} {y1} {x2} {y2} {duration}",
                deviceId,
                5000
            );
        }

        public static void PressKey(string deviceId, int keyCode)
        {
            ADBService.RunCMDNoReturn($"shell input keyevent {keyCode}", deviceId, 5000);
        }

        public static void TypeText(string deviceId, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var safeText = EscapeInputText(text);

            ADBService.RunCMDNoReturn($"shell input text \"{safeText}\"", deviceId, 5000);
        }

        private static string EscapeInputText(string text)
        {
            return text
                .Replace("\\", "\\\\")
                .Replace(" ", "%s")
                .Replace("\"", "\\\"")
                .Replace("&", "\\&")
                .Replace("|", "\\|")
                .Replace(";", "\\;")
                .Replace("<", "\\<")
                .Replace(">", "\\>")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }
    }
}
