using Microsoft.VisualBasic;
using H2PHONE.BuildProp;
using H2PHONE.Core.BuildProp;
using H2PHONE.Core.Enums;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.RandomInfo;
using H2PHONE.Core.Services.Script;
using H2PHONE.Core.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Constants = H2PHONE.Core.Enums.Constants;
using H2PHONE.Core.Models.Proxy;
using static H2PHONE.Core.Services.Android.ADBCommandService;

namespace H2PHONE.Core.Services.Android
{
    public static class ADBService
    {
        private const string AdbKeyboardInputMethod = "com.android.adbkeyboard/.AdbIME";
        private static readonly string[] SocPropertyKeys =
        {
            BuildKeys.Common.SOC_MODEL,
            BuildKeys.Common.SOC_MANUFACTURER
        };
        private static void WriteMiInfo(
            string deviceId,
            string folderPath,
            string fileName,
            string? value,
            bool encrypt = true
        )
        {
            if (string.IsNullOrEmpty(folderPath) || string.IsNullOrEmpty(fileName))
            {
                return;
            }

            string finalValue = encrypt ? AESService.Encrypt(value ?? string.Empty) : value ?? string.Empty;

            RunDeviceCommandNoReturn(
                $"shell \"printf '{finalValue}' > {folderPath}/{fileName}\"",
                deviceId,
                5000
            );
        }

        private static void RemovePaths(string deviceId, IEnumerable<string> paths, int timeout = 5000)
        {
            foreach (string path in paths)
            {
                RunDeviceCommandNoReturn($"shell rm -rf {path}", deviceId, timeout);
            }
        }

        private static readonly string[] LineSeparators = { "\r\n", "\n" };
        private static readonly object AdbServerRecoveryLock = new();
        private static readonly TimeSpan AdbServerRecoveryCooldown = TimeSpan.FromSeconds(30);
        private static DateTimeOffset _lastAdbServerRecoveryAt = DateTimeOffset.MinValue;

        private static readonly string[] SystemStatsPaths =
        {
            "/data/system/graphicsstats/*",
            "/data/system/dropbox/*",
            "/data/system/netstats/*",
            "/data/system/procstats/*",
            "/data/system/usagestats/*",
            "/data/system/syncmanager-log/*"
        };

        private static readonly string[] SystemCleanPaths =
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

        public static string GetTWRPVersion(string deviceId)
        {
            const string commandline = "shell twrp --version";
            const string versionPrefix = "twrp version";

            for (int retries = 10; retries > 0; retries--)
            {
                string output = RunDeviceCommand(commandline, deviceId);
                int versionIndex = output.IndexOf(versionPrefix, StringComparison.OrdinalIgnoreCase);
                if (versionIndex >= 0)
                {
                    output = output.Replace("\n", string.Empty).Replace("\r", string.Empty);
                    versionIndex = output.IndexOf(versionPrefix, StringComparison.OrdinalIgnoreCase);
                    string version = output.Substring(versionIndex + versionPrefix.Length + 1);
                    if (!string.IsNullOrEmpty(version))
                    {
                        return version;
                    }
                }

                Thread.Sleep(500);
            }

            return string.Empty;
        }



        public static List<DeviceModel> GetAllSerials()
        {
            List<DeviceModel> devices = new List<DeviceModel>();
            int attemptCount = 0;
            while (devices.Count == 0 && attemptCount++ < 5)
            {
                string[] deviceLines = RunAdbCommand("devices", 0)
                    .Replace("List of devices attached\r\n", string.Empty)
                    .Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries);
                if (deviceLines.Length != 0)
                {
                    string[] deviceLinesToProcess = deviceLines;
                    foreach (string deviceLine in deviceLinesToProcess)
                    {
                        DeviceStatus deviceStatus = (!deviceLine.Contains("device")) ? ((!deviceLine.Contains("recovery")) ? DeviceStatus.Offline : DeviceStatus.Recovery) : DeviceStatus.Online;
                        if (deviceStatus == DeviceStatus.Online || deviceStatus == DeviceStatus.Recovery)
                        {
                            string deviceId = deviceLine.Split(new char[]
                            {
                                '\t'
                            })[0];
                            devices.Add(new DeviceModel
                            {
                                DeviceId = deviceId,
                                Status = deviceStatus
                            });
                        }
                    }
                }
            }
            return devices;
        }

        public static List<DeviceModel> GetCurrentDevices()
        {
            List<DeviceModel> devices = new List<DeviceModel>();
            string[] deviceLines = GetDeviceLinesWithUnauthorizedRecovery();
            foreach (string deviceLine in deviceLines)
            {
                DeviceStatus deviceStatus = (!deviceLine.Contains("device")) ? ((!deviceLine.Contains("recovery")) ? DeviceStatus.Offline : DeviceStatus.Recovery) : DeviceStatus.Online;
                if (deviceStatus == DeviceStatus.Online || deviceStatus == DeviceStatus.Recovery)
                {
                    string deviceId = deviceLine.Split(new char[]
                    {
                        '\t'
                    })[0];

                    if (deviceId.StartsWith("emulator-", StringComparison.OrdinalIgnoreCase))
                        continue;

                    PhoneType phoneTypeV = GetPhoneTypeV2(deviceId, deviceStatus);
                    int originOS = GetOriginOS(phoneTypeV);
                    string passSafetyNetStr = GetPassSafetyNetStr(phoneTypeV);
                    if (IsCurrentDeviceVisible(deviceStatus, phoneTypeV))
                    {
                        devices.Add(new DeviceModel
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
            return devices;
        }

        public static string[] GetActiveAdbDeviceIds()
        {
            return GetDeviceLines().Select(deviceLine =>
                {
                string[] parts = deviceLine.Split('\t', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2 || parts[0].StartsWith("emulator-", StringComparison.OrdinalIgnoreCase))
                    return null;

                return parts[1] is "device" or "recovery" ? parts[0] : null;
                })
                .Where(deviceId => deviceId != null)
                .Cast<string>()
                .ToArray();
        }

        internal static bool IsCurrentDeviceVisible(DeviceStatus status, PhoneType phoneType)
        {
            return status == DeviceStatus.Recovery || phoneType > PhoneType.Unknow;
        }

        private static string[] GetDeviceLinesWithUnauthorizedRecovery()
        {
            string[] deviceLines = GetDeviceLines();
            if (!deviceLines.Any(IsUnauthorizedDeviceLine))
            {
                return deviceLines;
            }

            lock (AdbServerRecoveryLock)
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                if (now - _lastAdbServerRecoveryAt < AdbServerRecoveryCooldown)
                {
                    return GetDeviceLines();
                }

                RunAdbCommand("kill-server", 0);

                // `adb devices` automatically starts the ADB server again.
                string[] refreshedDeviceLines = GetDeviceLines();
                _lastAdbServerRecoveryAt = now;
                return refreshedDeviceLines;
            }
        }

        private static string[] GetDeviceLines()
        {
            return RunAdbCommand("devices", 0)
                .Replace("List of devices attached\r\n", string.Empty)
                .Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries);
        }

        public static bool IsDeviceInRecovery(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                return false;
            }

            return GetDeviceLines().Any(deviceLine =>
            {
                string[] columns = deviceLine.Split(
                    new[] { ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries
                );

                return columns.Length >= 2 &&
                    string.Equals(columns[0], deviceId, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(columns[1], "recovery", StringComparison.OrdinalIgnoreCase);
            });
        }

        public static bool IsDeviceAdbOffline(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) return false;
            return GetDeviceLines().Any(deviceLine =>
                IsExplicitOfflineLine(deviceLine, deviceId));
        }

        private static bool IsExplicitOfflineLine(string deviceLine, string deviceId)
        {
            string[] columns = deviceLine.Split(
                new[] { ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries
            );

            return columns.Length >= 2 &&
                string.Equals(columns[0], deviceId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(columns[1], "offline", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsUnauthorizedDeviceLine(string deviceLine)
        {
            string[] columns = deviceLine.Split(
                new[] { ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries
            );

            return columns.Length >= 2 &&
                string.Equals(columns[1], "unauthorized", StringComparison.OrdinalIgnoreCase);
        }

        public static DeviceStatus GetDeviceStatus(string deviceId)
        {
            bool isConnected = !RunDeviceCommand("shell getprop", deviceId).Contains("no devices/emulators found");
            DeviceStatus result;
            if (isConnected)
            {
                result = DeviceStatus.ReadyToChange;
            }
            else
            {
                result = DeviceStatus.Undefined;
            }
            return result;
        }

        public static bool IsBootCompleted(string deviceSerial)
        {
            return IsBootPropertyValue(
                RunDeviceCommand("shell getprop sys.boot_completed", deviceSerial),
                "1"
            );
        }

        public static bool IsBootAnimationStopped(string deviceSerial)
        {
            return IsBootPropertyValue(
                RunDeviceCommand("shell getprop init.svc.bootanim", deviceSerial),
                "stopped"
            );
        }

        private static bool IsBootPropertyValue(string output, string expectedValue)
        {
            return string.Equals(
                output.Trim(),
                expectedValue,
                StringComparison.OrdinalIgnoreCase
            );
        }

        public static bool HasSimcardInserted(string deviceId)
        {
            return RunDeviceCommand("shell service call phone 78", deviceId).Contains("1");
        }

        public static string GetOneAccountGoogle(string deviceId)
        {
            string accountsXml = RunDeviceCommand("shell cat /data/system/sync/accounts.xml", deviceId);
            bool isAccountDataEmpty = string.IsNullOrEmpty(accountsXml);
            string result;
            if (isAccountDataEmpty)
            {
                result = string.Empty;
            }
            else
            {
                try
                {
                    result = XmlService.GetGoogleAccountFromXML(accountsXml);
                }
                catch (Exception)
                {
                    result = string.Empty;
                }
            }
            return result;
        }

        public static List<string> GetAllGoogleAccount(string deviceId)
        {
            Regex regex = new Regex("([a-zA-Z0-9]+[a-zA-Z0-9\\.]*[a-zA-Z0-9]+)@(gmail)\\.(com)");
            List<string> accounts = new List<string>();
            try
            {
                List<string> accountLines = RunDeviceCommand("shell \"dumpsys account | grep '@gmail.com, type=com.google}'\"", deviceId).Split(new char[]
                {
                    '\n'
                }).ToList<string>();
                if (accountLines.Count > 0)
                {
                    foreach (string input in accountLines)
                    {
                        Match match = regex.Match(input);
                        bool success = match.Success;
                        if (success)
                        {
                            accounts.Add(match.Value);
                        }
                    }
                }
            }
            catch
            {
                accounts = new List<string>();
            }
            return accounts;
        }

        public static List<string> Get3rdPackagesFromDevice(string deviceId)
        {
            return GetPackages(deviceId, "shell pm list packages -3");
        }

        public static List<string> GetSystemPackagesFromDevice(string deviceId)
        {
            return GetPackages(deviceId, "shell pm list packages -s");
        }

        public static bool PackageIsInstalled(string package, string deviceId)
        {
            return GetPackageArray(deviceId, "shell pm list packages")
                .Any(x => x.Equals(package, StringComparison.OrdinalIgnoreCase));
        }

        private static List<string> GetPackages(string deviceId, string command)
        {
            string[] packages = GetPackageArray(deviceId, command);
            Array.Sort(packages, StringComparer.CurrentCulture);
            return packages.ToList();
        }

        private static string[] GetPackageArray(string deviceId, string command)
        {
            return RunDeviceCommand(command, deviceId)
                .Replace("package:", string.Empty)
                .Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries);
        }

        public static Dictionary<string, string> GetSystemProperties(string deviceId)
        {
            Dictionary<string, string> properties = new Dictionary<string, string>();
            string[] propertyLines = RunDeviceCommand("shell getprop", deviceId).Trim().Split(new string[]
            {
                "\r\n"
            }, StringSplitOptions.None);
            foreach (string propertyLine in propertyLines)
            {
                if (!string.IsNullOrEmpty(propertyLine) && propertyLine[0] == '[' && propertyLine[propertyLine.Length - 1] == ']')
                {
                    string propertyEntry = propertyLine.Replace("[", string.Empty).Replace("]", string.Empty);
                    properties.Add(propertyEntry.Substring(0, propertyEntry.IndexOf(":")), propertyEntry.Substring(propertyEntry.IndexOf(":") + 2));
                }
            }

            return properties;
        }

        private static string ConvertFromResultParcel(string resultParcel)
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

        public static string GetPhoneInfo(string deviceId, int infoType, string optional_param = "")
        {
            return ConvertFromResultParcel(RunDeviceCommand(string.Format("shell service call iphonesubinfo {0} {1}", infoType, optional_param), deviceId));
        }

        public static void DeleteMiInfo(string deviceId)
        {
            RunDeviceCommandNoReturn("shell \"rm -rf /data/mi_info\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /system/system/etc/mi_info\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /system/etc/mi_info\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /system_root/system/etc/mi_info\"", deviceId, 5000);
        }

        public static string CreateMiInfo(string deviceId)
        {
            DeleteMiInfo(deviceId);
            RunDeviceCommandNoReturn("shell \"mkdir /system/etc/mi_info\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"mkdir /system_root/system/etc/mi_info\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"mkdir /system/system/etc/mi_info\"", deviceId, 5000);
            return "/system/system/etc/mi_info";
        }

        public static string CreateMiInfo(DeviceModel device, bool delete = true)
        {
            if (delete)
            {
                DeleteMiInfo(device.DeviceId);
            }
            string result;
            switch (device.PhoneType)
            {
                case PhoneType.XiaoMiA1:
                    RunDeviceCommandNoReturn("shell \"mkdir /system/system/etc/mi_info\"", device.DeviceId, 5000);
                    result = "/system/system/etc/mi_info";
                    break;
                case PhoneType.SamsungS7:
                case PhoneType.SamsungS9:
                case PhoneType.SamsungS9New:
                case PhoneType.XiaoMiA1New:
                    RunDeviceCommandNoReturn("shell \"mkdir /system/etc/mi_info\"", device.DeviceId, 5000);
                    result = "/system/etc/mi_info";
                    break;
                case PhoneType.Pixel3a:
                case PhoneType.Pixel3aXL:
                case PhoneType.Pixel3:
                case PhoneType.Pixel3XL:
                case PhoneType.Pixel4:
                case PhoneType.Pixel4XL:
                    RunDeviceCommandNoReturn("shell \"mkdir /system_root/system/etc/mi_info\"", device.DeviceId, 5000);
                    result = "/system_root/system/etc/mi_info";
                    break;
                default:
                    result = string.Empty;
                    break;
            }
            return result;
        }

        public static void FakeInfoROM(string deviceId, DeviceModel device, bool isFakeSIM, bool isFakeWifiMacAddr, bool isFakeDeviceMacAddr)
        {
            string miInfoPath = CreateMiInfo(device, true);

            if (!string.IsNullOrEmpty(device.WifiSSID))
            {
                WriteMiInfo(deviceId, miInfoPath, "ssid", device.WifiSSID);
            }

            WriteMiInfo(deviceId, miInfoPath, "android_id", device.AndroidId);
            WriteMiInfo(deviceId, miInfoPath, "imei0", device.Imei);
            WriteMiInfo(deviceId, miInfoPath, "imei1", device.Imei1);
            WriteMiInfo(deviceId, miInfoPath, "meid", device.Imei != null && device.Imei.Length >= 13 ? device.Imei.Substring(0, 13) : device.Imei);
            WriteMiInfo(deviceId, miInfoPath, "serial_number", device.SerialNo);
            WriteMiInfo(deviceId, miInfoPath, "serialno_test", device.SerialNo, false);
            WriteMiInfo(deviceId, miInfoPath, "description", device.BuildDescription);
            WriteMiInfo(deviceId, miInfoPath, "bootloader", device.Bootloader);
            WriteMiInfo(deviceId, miInfoPath, "bootloader_test", device.Bootloader, false);
            WriteMiInfo(deviceId, miInfoPath, "model", device.Model);
            WriteMiInfo(deviceId, miInfoPath, "model_test", device.Model, false);
            WriteMiInfo(deviceId, miInfoPath, "manufacturer", device.Manufacturer);
            WriteMiInfo(deviceId, miInfoPath, "brand", device.Brand);
            WriteMiInfo(deviceId, miInfoPath, "brand_test", device.Brand, false);
            WriteMiInfo(deviceId, miInfoPath, "hardware", device.Hardware);
            WriteMiInfo(deviceId, miInfoPath, "hardware_test", device.Hardware, false);
            WriteMiInfo(deviceId, miInfoPath, "baseband", device.Baseband);
            WriteMiInfo(deviceId, miInfoPath, "platform", device.Platform);
            WriteMiInfo(deviceId, miInfoPath, "incremental", device.BuildIncremental);
            WriteMiInfo(deviceId, miInfoPath, "board", device.Board);
            WriteMiInfo(deviceId, miInfoPath, "product", device.Product);
            WriteMiInfo(deviceId, miInfoPath, "code", device.Code);
            WriteMiInfo(deviceId, miInfoPath, "code_test", device.Code, false);
            WriteMiInfo(deviceId, miInfoPath, "date", device.BuildDate);
            WriteMiInfo(deviceId, miInfoPath, "date_utc", device.BuildDateUtc);
            WriteMiInfo(deviceId, miInfoPath, "display_id", device.BuildDisplayId);
            WriteMiInfo(deviceId, miInfoPath, "fingerprint", device.Fingerprint);
            WriteMiInfo(deviceId, miInfoPath, "id", device.BuildId);
            WriteMiInfo(deviceId, miInfoPath, "build_id", device.BuildId);
            WriteMiInfo(deviceId, miInfoPath, "release", device.Release);
            WriteMiInfo(deviceId, miInfoPath, "release_test", device.Release, false);
            WriteMiInfo(deviceId, miInfoPath, "security_patch", device.SecurityPath);
            WriteMiInfo(deviceId, miInfoPath, "security_patch_test", device.SecurityPath, false);
            WriteMiInfo(deviceId, miInfoPath, "build_flavor", device.BuildFlavor);
            WriteMiInfo(deviceId, miInfoPath, "build_host", device.BuildHost);
            WriteMiInfo(deviceId, miInfoPath, "gl_vendor", device.GLVendor);
            WriteMiInfo(deviceId, miInfoPath, "gl_renderer", device.GLRenderer);
            WriteMiInfo(deviceId, miInfoPath, "sdk", device.SDK);
            WriteMiInfo(deviceId, miInfoPath, "timezone", device.Timezone);

            // Thông tin bổ sung mới
            WriteMiInfo(deviceId, miInfoPath, "device_name", device.Name);
            WriteMiInfo(deviceId, miInfoPath, "radio_version", device.RadioVersion);
            WriteMiInfo(deviceId, miInfoPath, "altitude", device.Altitude);
            WriteMiInfo(deviceId, miInfoPath, "country_code", device.CountryCode);
            WriteMiInfo(deviceId, miInfoPath, "language", device.Language);
            WriteMiInfo(deviceId, miInfoPath, "locale_language", device.LocaleLanguage);
            WriteMiInfo(deviceId, miInfoPath, "locale_country", device.LocaleCountry);
            WriteMiInfo(deviceId, miInfoPath, "gaid", device.Gaid);
            WriteMiInfo(deviceId, miInfoPath, "gsf", device.Gsf);
            WriteMiInfo(deviceId, miInfoPath, "gpu", device.Gpu);
            WriteMiInfo(deviceId, miInfoPath, "safety_net", device.Safety_net);
            WriteMiInfo(deviceId, miInfoPath, "tags", device.Tags);
            WriteMiInfo(deviceId, miInfoPath, "soc_model", device.Platform);
            WriteMiInfo(
                deviceId,
                miInfoPath,
                "soc_manufacturer",
                RandomService.GetSocManufacturer(device.Platform, device.Manufacturer)
            );

            if (isFakeWifiMacAddr)
            {
                WriteMiInfo(deviceId, miInfoPath, "bluetooth_mac_address", device.BlueToothMacAddress);
            }

            if (isFakeSIM)
            {
                WriteMiInfo(deviceId, miInfoPath, "eid", device.EID);
            }
            //
            if (isFakeDeviceMacAddr && isFakeWifiMacAddr)
            {
                WriteMiInfo(deviceId, miInfoPath, "mac_address", device.PhoneMacAddress);
            }

            if (isFakeWifiMacAddr)
            {
                WriteMiInfo(deviceId, miInfoPath, "wifi_mac_address", device.WifiMacAddress);
                WriteMiInfo(deviceId, miInfoPath, "bssid", device.BSSID);
            }

            if (device.PhoneType == PhoneType.XiaoMiA1)
            {
                device.Latitude = "";
                device.Longitude = "";
            }

            if (!string.IsNullOrEmpty(device.Latitude) && !string.IsNullOrEmpty(device.Longitude) && device.PhoneType != PhoneType.XiaoMiA1)
            {
                WriteMiInfo(deviceId, miInfoPath, "latitude", device.Latitude);
                WriteMiInfo(deviceId, miInfoPath, "longitude", device.Longitude);
            }

            WriteMiInfo(deviceId, miInfoPath, "network_country", device.SimOperatorCountry);

            if (isFakeSIM)
            {
                WriteMiInfo(deviceId, miInfoPath, "phone_number", device.SimPhoneNumber);
                WriteMiInfo(deviceId, miInfoPath, "imsi", device.IMSI);
                WriteMiInfo(deviceId, miInfoPath, "iccid", device.ICCID);
                WriteMiInfo(deviceId, miInfoPath, "network_name", device.SimOperatorName);
                WriteMiInfo(deviceId, miInfoPath, "network_numeric", device.SimOperatorNumeric);
            }
        }

        public static void ChangeTimezoneInTWRP(string deviceId, string newTimezone)
        {
            string input = (from x in RunDeviceCommand("shell cat /data/property/persistent_properties", deviceId).Split(new char[]
            {
                '\n'
            }).ToList<string>()
                            where x.Contains("persist.sys.timezone")
                            select x).FirstOrDefault<string>()?.Replace("persist.sys.timezone", string.Empty) ?? string.Empty;
            RunDeviceCommandNoReturn(string.Format("shell \"sed -i 's|{0}|{1}|g' {2}\" ", new Regex("[^a-zA-Z0-9/_]").Replace(input, ""), newTimezone, "/data/property/persistent_properties"), deviceId, 5000);
            RunDeviceCommand("shell cat /data/property/persistent_properties", deviceId);
            RunDeviceCommandNoReturn("shell chmod 600 /data/property/persistent_properties", deviceId, 5000);
        }

        public static void ChangeLocaleInTWRP(string deviceId, string language, string localeLanguage, string localeCountry)
        {
            if (!TryResolveLocale(
                    language,
                    localeLanguage,
                    localeCountry,
                    out string resolvedLanguage,
                    out string resolvedCountry,
                    out string finalLocale))
            {
                return;
            }

            string filePath = "/data/property/persistent_properties";

            SetPersistentPropertyInTWRP(
                deviceId,
                filePath,
                "persist.sys.language",
                resolvedLanguage
            );

            if (!string.IsNullOrWhiteSpace(resolvedCountry))
            {
                SetPersistentPropertyInTWRP(
                    deviceId,
                    filePath,
                    "persist.sys.country",
                    resolvedCountry
                );
            }

            SetPersistentPropertyInTWRP(
                deviceId,
                filePath,
                "persist.sys.locale",
                finalLocale
            );

            RunDeviceCommandNoReturn("shell chmod 600 " + filePath, deviceId, 5000);
        }

        private static void SetPersistentPropertyInTWRP(
            string deviceId,
            string filePath,
            string propertyName,
            string propertyValue)
        {
            string currentLine = RunDeviceCommand("shell cat " + filePath, deviceId)
                .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(line => line.StartsWith(propertyName + "=", StringComparison.Ordinal))?
                .Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(currentLine))
            {
                RunDeviceCommandNoReturn(
                    $"shell \"echo '{propertyName}={propertyValue}' >> {filePath}\"",
                    deviceId,
                    5000
                );
            }
            else
            {
                RunDeviceCommandNoReturn(
                    $"shell \"sed -i 's|{Regex.Escape(currentLine)}|" +
                    $"{propertyName}={propertyValue}|g' {filePath}\"",
                    deviceId,
                    5000
                );
            }
        }

        public static void RemoveLockScreenAndroid10Only(string deviceId)
        {
            RemoveFile("/data/system/locksettings*", deviceId);
            RemoveFile("/data/misc/keystore/user_0/*", deviceId);
        }

        public static bool IsSystemMounted(DeviceModel device)
        {
            bool result;
            switch (device.PhoneType)
            {
                case PhoneType.XiaoMiA1:
                    result = IsPathExists(device.DeviceId, "/system/system/etc");
                    break;
                case PhoneType.SamsungS7:
                case PhoneType.SamsungS9:
                case PhoneType.SamsungS9New:
                case PhoneType.XiaoMiA1New:
                    result = IsPathExists(device.DeviceId, "/system/etc");
                    break;
                case PhoneType.Pixel3a:
                case PhoneType.Pixel3aXL:
                case PhoneType.Pixel3:
                case PhoneType.Pixel3XL:
                case PhoneType.Pixel4:
                case PhoneType.Pixel4XL:
                    result = IsPathExists(device.DeviceId, "/system_root/system/etc");
                    break;
                default:
                    result = false;
                    break;
            }
            return result;
        }

        public static void FakeLocationOnly(string deviceId, DeviceModel device, string lat, string lon)
        {
            string miInfoPath = CreateMiInfo(device, false);
            if (!string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon))
            {
                WriteMiInfo(deviceId, miInfoPath, "latitude", lat);
                WriteMiInfo(deviceId, miInfoPath, "longitude", lon);
            }
        }

        public static void SetAdbRoot(string deviceSerial)
        {
            RunDeviceCommandNoReturn("root", deviceSerial, 5000);
            RunDeviceCommandNoReturn("remount", deviceSerial, 5000);
        }

        public static void PullOrPushFile(FileTransferAction action, string sourcePath, string destinationPath, string deviceSerial)
        {
            CreateTempFolder(deviceSerial);
            RunDeviceCommand(string.Concat(new string[]
            {
                (Enum.GetName(typeof(FileTransferAction), action) ?? string.Empty).ToLower(),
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
                string path = AppStoragePathService.Default.GetDevicePath(deviceSerial);
                if (!Directory.Exists(path))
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

        public static void DeleteTempFolder(string deviceSerial)
        {
            try
            {
                string path = AppStoragePathService.Default.GetDevicePath(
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

        public static void DeleteTempFile(string deviceSerial, string fileName)
        {
            try
            {
                string deviceFolder = AppStoragePathService.Default.GetDevicePath(
                    deviceSerial
                );
                string filePath = Path.GetFullPath(
                    Path.Combine(deviceFolder, fileName)
                );
                string expectedFolder = Path.GetFullPath(deviceFolder) + Path.DirectorySeparatorChar;

                if (
                    filePath.StartsWith(expectedFolder, StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(filePath)
                )
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception exception)
            {
                Console.WriteLine(
                    $"Delete temp file failed: {exception.Message}"
                );
            }
        }


        private static bool ChangeBuildPropFile(
            string deviceSerial,
            string androidBuildPropPath,
            Dictionary<string, string> newValues
        )
        {
            string localBuildPropPath = AppStoragePathService.Default.GetDevicePath(deviceSerial, "build.prop");

            PullOrPushFile(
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

                if (newValues.TryGetValue(key, out string? value) && !string.IsNullOrEmpty(value))
                {
                    lines[i] = key + "=" + value;
                }
            }

            File.WriteAllLines(localBuildPropPath, lines.ToArray());

            PullOrPushFile(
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
            string localBuildPropPath = AppStoragePathService.Default.GetDevicePath(deviceSerial, "build.prop");

            PullOrPushFile(FileTransferAction.PULL, androidBuildPropPath, localBuildPropPath, deviceSerial);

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
            PullOrPushFile(FileTransferAction.PUSH, localBuildPropPath, androidBuildPropPath, deviceSerial);
            Thread.Sleep(100);

            File.Delete(localBuildPropPath);

            return true;
        }

        private static bool ReplaceBuildPropInTWRPFileStrict(string deviceSerial, string androidBuildPropPath, Dictionary<string, string> buildInfo)
        {
            string localBuildPropPath = AppStoragePathService.Default.GetDevicePath(deviceSerial, "build.prop");

            PullOrPushFile(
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

            AddMissingSocPropertiesToLocalFile(androidBuildPropPath, props, buildInfo);

            if (props.Count == 0 || props.Last<string>() != "")
            {
                props.Add("");
            }

            File.WriteAllLines(localBuildPropPath, props.ToArray());

            Thread.Sleep(100);
            PullOrPushFile(FileTransferAction.PUSH, localBuildPropPath, androidBuildPropPath, deviceSerial);
            Thread.Sleep(100);

            File.Delete(localBuildPropPath);

            return true;
        }


        private static void AddMissingSocPropertiesToLocalFile(
            string androidBuildPropPath,
            List<string> props,
            IReadOnlyDictionary<string, string> buildInfo)
        {
            if (!IsVendorBuildProp(androidBuildPropPath))
            {
                return;
            }

            foreach (string key in SocPropertyKeys)
            {
                bool keyExists = props.Any(line =>
                    line.StartsWith(key + "=", StringComparison.Ordinal));

                if (!keyExists &&
                    buildInfo.TryGetValue(key, out string? value) &&
                    !string.IsNullOrWhiteSpace(value))
                {
                    props.Add(key + "=" + value);
                }
            }
        }

        private static void AddMissingSocPropertiesViaShell(
            string androidBuildPropPath,
            IReadOnlyDictionary<string, string> buildInfo,
            string deviceId)
        {
            if (!IsVendorBuildProp(androidBuildPropPath))
            {
                return;
            }

            foreach (string key in SocPropertyKeys)
            {
                if (!buildInfo.TryGetValue(key, out string? value) ||
                    string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                string escapedValue = value.Replace("'", "'\\''");

                RunDeviceCommandNoReturn(
                    $"shell \"grep -q '^{key}=' {androidBuildPropPath} || " +
                    $"printf '\\n{key}={escapedValue}\\n' >> {androidBuildPropPath}\"",
                    deviceId,
                    5000
                );
            }
        }

        private static bool IsVendorBuildProp(string path)
        {
            string normalizedPath = path.Replace('\\', '/').TrimStart('/');
            return normalizedPath.EndsWith(
                "vendor/build.prop",
                StringComparison.OrdinalIgnoreCase
            );
        }

        public static bool ChangeDefaultBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ReplaceBuildPropInTWRPFile(deviceSerial, "default.prop", buildInfo);
        }

        public static bool ChangeProductBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ReplaceBuildPropInTWRPFile(deviceSerial, "/system/product/build.prop", buildInfo);
        }

        public static bool ChangeODMBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ReplaceBuildPropInTWRPFile(deviceSerial, "/vendor/odm/etc/build.prop", buildInfo);
        }

        public static bool ChangeSystemBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ReplaceBuildPropInTWRPFile(deviceSerial, "/system/build.prop", buildInfo);
        }

        public static bool ChangeVendorBuildPropInTWRP(string deviceSerial, Dictionary<string, string> buildInfo)
        {
            return ReplaceBuildPropInTWRPFile(deviceSerial, "/vendor/build.prop", buildInfo);
        }

        public static bool ChangeBuildPropInTWRP(string deviceSerial, string buildPropPath, Dictionary<string, string> buildInfo)
        {
            return ReplaceBuildPropInTWRPFileStrict(deviceSerial, buildPropPath, buildInfo);
        }


        private static void ReplaceBuildProp(string androidFilePath, Dictionary<string, string> newSettingValues, string deviceId)
        {
            string buildPropContent = RunDeviceCommand("shell cat " + androidFilePath, deviceId);
            foreach (KeyValuePair<string, string> keyValuePair in newSettingValues)
            {
                int propertyIndex = buildPropContent.IndexOf(keyValuePair.Key);
                if (keyValuePair.Key == "ro.build.product")
                {
                    propertyIndex = buildPropContent.LastIndexOf(keyValuePair.Key);
                }
                if (propertyIndex >= 0)
                {
                    string currentPropertyLine = buildPropContent.Substring(propertyIndex, buildPropContent.IndexOf('\n', propertyIndex) - propertyIndex - 1);
                    if (currentPropertyLine.Contains(keyValuePair.Key + "="))
                    {
                        RunDeviceCommandNoReturn(string.Format("shell \"sed -i 's|{0}|{1}|g' {2}\" ", currentPropertyLine, (keyValuePair.Key + "=" + keyValuePair.Value).Replace("/", "\\/"), androidFilePath), deviceId, 5000);
                    }
                    else
                    {
                        Console.WriteLine("No key for replace...");
                    }
                }
            }

            AddMissingSocPropertiesViaShell(androidFilePath, newSettingValues, deviceId);
        }

        private static void RemoveBuildProp(string androidFilePath, List<string> keys, string deviceId)
        {
            string buildPropContent = RunDeviceCommand("shell cat " + androidFilePath, deviceId);
            foreach (string propertyKey in keys)
            {
                int propertyIndex = buildPropContent.IndexOf(propertyKey);
                if (propertyIndex >= 0)
                {
                    string currentPropertyLine = buildPropContent.Substring(propertyIndex, buildPropContent.IndexOf('\n', propertyIndex) - propertyIndex - 1);
                    if (currentPropertyLine.Contains(propertyKey + "="))
                    {
                        RunDeviceCommandNoReturn(string.Format("shell \"sed -i 's|{0}|{1}|g' {2}\" ", currentPropertyLine, string.Format("#Removed_By_MiChangerPlus", propertyKey), androidFilePath), deviceId, 5000);
                    }
                    else
                    {
                        Console.WriteLine("No key for replace...");
                    }
                }
            }
        }

        public static void ClearSystemStats(string deviceId)
        {
            RemovePaths(deviceId, SystemStatsPaths);
        }

        public static void ResetFactoryInTWRP(string deviceId, int version)
        {
            RunDeviceCommandNoReturn("shell twrp wipe cache", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp wipe dalvik", deviceId, 5000);

            RemovePaths(deviceId, SystemStatsPaths);
            RemovePaths(deviceId, SystemCleanPaths);

            List<string> allFromPath = GetAllFromPath(deviceId, "/data");
            if (!(allFromPath.Count <= 0))
            {
                allFromPath.Remove("misc");
                allFromPath.Remove("property");
                allFromPath.Remove("system");
                allFromPath.Remove("unencrypted");
                if (!(allFromPath.Count <= 0))
                {
                    if (version == 11)
                    {
                        RunDeviceCommandNoReturn("shell \"find /data/data/*/* | grep -v 'spblob' | xargs rm -rf\"", deviceId, 5000);
                        allFromPath.Remove("data");
                    }
                    foreach (string dataEntry in allFromPath)
                    {
                        RemoveFile("/data/" + dataEntry, deviceId);
                    }
                }
            }
        }

        public static void CleanGMSPackagesAndAccounts(string deviceSerial, int version, string packgesXmlPath = "", bool deleteUserApp = true)
        {
            foreach (string packageName in new List<string>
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
                if (version == 11)
                {
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/data/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user_de/0/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user/0/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "/*\"", deviceSerial, 5000);
                }
                else
                {
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/data/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user_de/0/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user/0/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "/\"", deviceSerial, 5000);
                }
            }
            if (deleteUserApp)
            {
                DeleteDataUserApp(deviceSerial, "com.android.vending", version);
                DeleteDataUserApp(deviceSerial, "com.google.android.gms", version);
                DeleteDataUserApp(deviceSerial, "com.google.android.ims", version);
            }
            DeleteDataUserApp(deviceSerial, "com.google.android.webview", version);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/graphicsstats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/dropbox/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/netstats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/procstats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/usagestats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/syncmanager-log/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/log-files.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/last-header.txt", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/last-fstrim", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/entropy.dat", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/appops.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/cachequota.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/device_policies.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/diskstats_cache.json", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/job", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/notification_log*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/profiles.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/recoverablekeystore*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/slice", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/sync", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/watchlist*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/uiderrors.txt", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/users/0/registered_services", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/misc/keystore/user_0/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/local/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/drm", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/anr", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/package_cache", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_ce/0/launch_params/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/backup", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_ce/0/accounts*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_ce/0/recent*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_de/0/accounts*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_de/0/snapshots*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/users/0/settings_ssaid.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/tombstones", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_de/0/persisted_taskIds.txt", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell \"find /data/system_de/0/* | grep -v 'spblob' | xargs rm -rf\"", deviceSerial, 5000);
            if (!(string.IsNullOrEmpty(packgesXmlPath)))
            {
                try
                {
                    if (!Directory.Exists(packgesXmlPath))
                    {
                        Directory.CreateDirectory(packgesXmlPath);
                    }
                    string remotePackagesXmlPath = "/data/system/packages.xml";
                    string localPackagesXmlPath = packgesXmlPath + "\\packages.xml";
                    PullOrPushFile(FileTransferAction.PULL, remotePackagesXmlPath, localPackagesXmlPath, deviceSerial);
                    XmlService.EditDateTimeInstallGooglePackages(localPackagesXmlPath, new string[]
                    {
                        "com.google.android.gms",
                        "com.android.vending"
                    });
                    PullOrPushFile(FileTransferAction.PUSH, localPackagesXmlPath, remotePackagesXmlPath, deviceSerial);
                    UpdateDateTimeModification("priv-app", "Phonesky", deviceSerial);
                    UpdateDateTimeModification("priv-app", "PrebuiltGmsCorePi", deviceSerial);
                    UpdateDateTimeModification("priv-app", "GoogleServicesFramework", deviceSerial);
                    File.Delete(localPackagesXmlPath);
                }
                catch
                {
                }
            }
        }

        public static List<string> GetAllFromPath(string deviceId, string path)
        {
            List<string> pathEntries = new List<string>();
            try
            {
                pathEntries.AddRange(RunDeviceCommand("shell ls " + path, deviceId).Replace("\r", string.Empty).Split(new char[]
                {
                    '\n'
                }).ToList<string>());
                pathEntries.Remove(string.Empty);
            }
            catch
            {
                pathEntries = new List<string>();
            }
            return pathEntries;
        }

        public static void CleanSystemData(string deviceSerial, int version, string packgesXmlPath = "", bool deleteUserApp = true)
        {
            foreach (string packageName in new List<string>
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
                if (version == 11)
                {
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/data/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user_de/0/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user/0/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + packageName + "/*\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "/*\"", deviceSerial, 5000);
                }
                else
                {
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/data/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user_de/0/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/user/0/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + packageName + "\"", deviceSerial, 5000);
                    RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "\"", deviceSerial, 5000);
                }
            }
            if (deleteUserApp)
            {
                DeleteDataUserApp(deviceSerial, "com.android.vending", version);
                DeleteDataUserApp(deviceSerial, "com.google.android.gms", version);
                DeleteDataUserApp(deviceSerial, "com.google.android.ims", version);
            }
            DeleteDataUserApp(deviceSerial, "com.google.android.webview", version);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/graphicsstats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/dropbox/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/netstats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/procstats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/usagestats/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/syncmanager-log/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/log-files.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/last-header.txt", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/last-fstrim", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/entropy.dat", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/appops.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/cachequota.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/device_policies.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/diskstats_cache.json", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/job", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/notification_log*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/profiles.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/recoverablekeystore*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/slice", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/sync", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/package_cache", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/watchlist*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/uiderrors.txt", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/users/0/registered_services", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/misc/keystore/user_0/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/local/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/drm", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/anr", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_ce/0/launch_params/*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/backup", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_ce/0/recent*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_de/0/snapshots*", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system/users/0/settings_ssaid.xml", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/tombstones", deviceSerial, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/system_de/0/persisted_taskIds.txt", deviceSerial, 5000);
            if (!(string.IsNullOrEmpty(packgesXmlPath)))
            {
                try
                {
                    if (!Directory.Exists(packgesXmlPath))
                    {
                        Directory.CreateDirectory(packgesXmlPath);
                    }
                    string remotePackagesXmlPath = "/data/system/packages.xml";
                    string localPackagesXmlPath = packgesXmlPath + "\\packages.xml";
                    PullOrPushFile(FileTransferAction.PULL, remotePackagesXmlPath, localPackagesXmlPath, deviceSerial);
                    XmlService.EditDateTimeInstallGooglePackages(localPackagesXmlPath, new string[]
                    {
                        "com.google.android.gms",
                        "com.android.vending"
                    });
                    PullOrPushFile(FileTransferAction.PUSH, localPackagesXmlPath, remotePackagesXmlPath, deviceSerial);
                    UpdateDateTimeModification("priv-app", "Phonesky", deviceSerial);
                    UpdateDateTimeModification("priv-app", "PrebuiltGmsCorePi", deviceSerial);
                    UpdateDateTimeModification("priv-app", "GoogleServicesFramework", deviceSerial);
                    File.Delete(localPackagesXmlPath);
                }
                catch
                {
                }
            }
        }

        public static void DeleteDataUserApp(string deviceSerial, string package, int version)
        {
            string userAppPath = GetUserAppPath(deviceSerial, package, version);
            if (!string.IsNullOrEmpty(userAppPath))
            {
                RunDeviceCommandNoReturn("shell rm -rf " + userAppPath, deviceSerial, 5000);
            }
        }

        public static string GetUserAppPath(string deviceSerial, string package, int version)
        {
            if (version <= 10)
            {
                string? matchedPackageDirectory = (from s in RunDeviceCommand("shell ls /data/app/", deviceSerial).Split(new char[]
                {
                    '\n'
                }).ToList<string>()
                                                   where !string.IsNullOrWhiteSpace(s)
                                                   select s).Distinct<string>().ToList<string>().FirstOrDefault((string x) => x.Contains(package));
                if (!string.IsNullOrEmpty(matchedPackageDirectory))
                {
                    string userAppPath = "/data/app/" + matchedPackageDirectory.Replace("\r", string.Empty).Replace("\n", string.Empty);
                    if (version == 10)
                    {
                        return userAppPath + "/*";
                    }
                    return userAppPath;
                }
            }
            if (version >= 11)
            {
                string? matchedPackagePath = (from s in RunDeviceCommand("shell ls /data/app/*", deviceSerial).Replace(":\r\n", ":").Replace("\r", string.Empty).Split(new char[]
                {
                    '\n'
                }).ToList<string>()
                                              where !string.IsNullOrWhiteSpace(s)
                                              select s).Distinct<string>().ToList<string>().FirstOrDefault((string x) => x.Contains(package));
                if (!string.IsNullOrEmpty(matchedPackagePath))
                {
                    return matchedPackagePath.Replace(":", "/") + "/*";
                }
            }
            return string.Empty;
        }

        public static void CleanGoogleAppWhenRestore(string deviceSerial)
        {
            foreach (string packageName in new List<string>
            {
                "com.google.android.gm",
                "com.android.chrome",
                "com.google.android.youtube"
            })
            {
                RunDeviceCommandNoReturn("shell rm -rf /data/data/" + packageName, deviceSerial, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /data/user_de/0/" + packageName, deviceSerial, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /data/user/0/" + packageName, deviceSerial, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/Android/data/" + packageName, deviceSerial, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /data/misc/profiles/ref/" + packageName, deviceSerial, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /data/misc/profiles/cur/0/" + packageName, deviceSerial, 5000);
            }
        }

        public static void ForceStopPackage(string package, string deviceIP)
        {
            RunDeviceCommandNoReturn("shell \"am force-stop " + package + "\"", deviceIP, 5000);
        }

        public static void MoveFile(string source, string destination, string deviceIP)
        {
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"mv ",
                source,
                " ",
                destination,
                "\""
            }), deviceIP, 5000);
        }

        public static void WipePackage(string packageName, string deviceId)
        {
            if (!string.IsNullOrEmpty(packageName))
            {
                RunDeviceCommandNoReturn("shell pm clear " + packageName, deviceId, 5000);
            }
        }

        public static void UpdateDateTimeModification(string package, string deviceId)
        {
            RunDeviceCommandNoReturn("shell \"find ./data/app/" + package + "* -exec touch -m -a {} +\"", deviceId, 5000);
        }

        public static void UpdateDateTimeModification(string prefix, string appName, string deviceSerial)
        {
            RunDeviceCommandNoReturn(string.Format("shell \"find ./system/{1}/{0} -exec touch -m -a {{}} +\"", appName, prefix), deviceSerial, 5000);
            RunDeviceCommandNoReturn(string.Format("shell \"find ./system/{1}/{0}/{0}.apk -exec touch -m -a {{}} +\"", appName, prefix), deviceSerial, 5000);
        }

        public static void UpdateFileDateTimeModification(string filePath, string deviceId)
        {
            RunDeviceCommandNoReturn("shell \"find " + filePath + " -exec touch -m -a {} +\"", deviceId, 5000);
        }
        public static void PutSetting(string key, string value, string deviceId, string settingType = "global")
        {
            RunDeviceCommandNoReturn(string.Concat(new string[]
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
        public static void WipePackagesBeforeChangeInfo(string[] list3rdPackages, string deviceId, bool isNotClearCHPlay = false)
        {
            string[] first = new string[0];
            if (!isNotClearCHPlay)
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
            string[] packagesToWipe = first.Concat(list3rdPackages).ToArray<string>();
            foreach (string packageName in packagesToWipe)
            {
                if (!string.IsNullOrEmpty(packageName))
                {
                    ClearPackage(packageName, deviceId);
                }
            }
        }

        public static void WipePackagesInTWRPAfterChangeInfo(string[] list3rdPackages, string deviceId)
        {
            foreach (string packageName in list3rdPackages)
            {
                if (!string.IsNullOrEmpty(packageName))
                {
                    RunDeviceCommandNoReturn("shell rm -rf /data/data/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /data/user_de/0/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /sdcard/Android/data/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /data/misc/profiles/ref/0/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /data/misc/profiles/ref/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /data/misc/profiles/cur/0/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /data/misc/profiles/cur/" + packageName, deviceId, 5000);
                    RunDeviceCommandNoReturn("shell rm -rf /sdcard/Android/data/" + packageName, deviceId, 5000);
                }
            }
        }
        public static void WipePackagesChanger(string[] packages, string deviceId)
        {
            string sourcePath = "/data/system/packages.xml";
            Directory.CreateDirectory(AppStoragePathService.Default.GetDevicePath(deviceId));
            string localPackagesXmlPath = AppStoragePathService.Default.GetDevicePath(deviceId, "packages.xml");
            PullOrPushFile(FileTransferAction.PULL, sourcePath, AppStoragePathService.Default.GetDevicePath(deviceId), deviceId);
            packages = packages.Concat(new string[]
            {
                "com.google.android.gms",
                "com.android.vending"
            }).ToArray<string>();
            string[] packagesToWipe = packages;
            foreach (string packageName in packagesToWipe)
            {
                string randomizedPathSuffix = RandomService.GenerateBase64String();
                string destination = string.Concat(new string[]
                {
                    "/data/app/",
                    packageName,
                    "-",
                    randomizedPathSuffix,
                    "/"
                });
                string previousPackagePath = XmlService.EditPackagesInfo(localPackagesXmlPath, randomizedPathSuffix, "", new string[]
                {
                    packageName
                });
                if (!string.IsNullOrEmpty(previousPackagePath))
                {
                    MoveFile(previousPackagePath, destination, deviceId);
                }
                UpdateDateTimeModification(packageName, deviceId);
            }
            PullOrPushFile(FileTransferAction.PUSH, localPackagesXmlPath, "/data/system/", deviceId);
            UpdateFileDateTimeModification("./etc/security/otacerts.zip", deviceId);
            PutSetting(Constants.GlobalAndroidSettings.ANDROID_ID, RandomService.RandomAndroidId(), deviceId, "global");
            File.Delete(localPackagesXmlPath);
            Directory.Delete(AppStoragePathService.Default.GetDevicePath(deviceId), true);
        }
        public static void RestartDevice(string deviceId)
        {
            RunDeviceCommandNoReturn("reboot", deviceId, 5000);
        }
        public static void ChangeToRecoveryMode(string deviceId)
        {
            TimeSpan recoveryTimeout = TimeSpan.FromMinutes(6);
            Stopwatch recoveryStopwatch = Stopwatch.StartNew();

            RunDeviceCommandNoReturn("reboot recovery", deviceId, 5000);
            RunDeviceCommandNoReturn("wait-for-recovery", deviceId, 90000);

            string twrpversion = GetTWRPVersion(deviceId);
            while (string.IsNullOrEmpty(twrpversion))
            {
                if (recoveryStopwatch.Elapsed >= recoveryTimeout)
                {
                    throw new TimeoutException(
                        $"Thiết bị {deviceId} không vào được TWRP sau 6 phút."
                    );
                }

                Thread.Sleep(1000);
                twrpversion = GetTWRPVersion(deviceId);
            }
        }
        public static void MountFolderBeforeChange(string deviceId, bool remountrw = true)
        {
            RunDeviceCommandNoReturn("shell twrp mount /system", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /system_ext", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /vendor", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /product", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /odm", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /persist", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /firmware", deviceId, 5000);
            if (remountrw)
            {
                RunDeviceCommandNoReturn("shell twrp remountrw /system", deviceId, 5000);
                RunDeviceCommandNoReturn("shell twrp remountrw /vendor", deviceId, 5000);
                RunDeviceCommandNoReturn("shell twrp remountrw /odm", deviceId, 5000);
            }
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/system_root\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/system_ext\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/vendor\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/product\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/odm\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/persist\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/firmware\"", deviceId, 5000);
        }
        public static void MountFolderBeforeChangeS9(string deviceId)
        {
            RunDeviceCommandNoReturn("shell twrp mount /system", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /vendor", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp mount /odm", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp remountrw /system", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp remountrw /vendor", deviceId, 5000);
            RunDeviceCommandNoReturn("shell twrp remountrw /odm", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/system_root\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/vendor\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell mount -o remount,rw \"/odm\"", deviceId, 5000);
        }
        public static bool IsPixelDevice(DeviceModel device)
        {
            return device.PhoneType - PhoneType.Pixel3a <= 5;
        }

        public static bool SaveS9DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                CreateTempFolder(deviceId);
                BuildProp10 buildProp = new BuildProp10(deviceModel);
                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                string[] buildPropPaths = new string[]
                {
                    "default.prop",
                    "/system/product/build.prop",
                    "/vendor/odm/etc/build.prop",
                    "/system/build.prop",
                    "/vendor/build.prop"
                };
                foreach (string buildPropPath in buildPropPaths)
                {
                    ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp.info);
                    RemoveBuildProp(buildPropPath, removeBuildProp.info, deviceId);
                    ResetSEContext(buildPropPath, deviceId);
                }
                SetS9DeviceMAC(deviceId, isFakeWifiMacAddr && isFakeDeviceMacAddr);
                RemoveLockScreenAndroid10Only(deviceId);
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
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
                CreateTempFolder(deviceId);
                BuildProp10A1 buildProp10A = new BuildProp10A1(deviceModel);
                string[] buildPropPaths = new string[]
                {
                    "/default.prop",
                    "/prop.default",
                    "/system/product/build.prop",
                    "/system/vendor/odm/etc/build.prop",
                    "/system/build.prop",
                    "/system/vendor/build.prop"
                };
                foreach (string buildPropPath in buildPropPaths)
                {
                    ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp10A.info);
                    ResetSEContext(buildPropPath, deviceId);
                }
                SetS9DeviceMAC(deviceId, isFakeDeviceMacAddr && isFakeWifiMacAddr);
                if (isFakeWifiMacAddr)
                {
                    FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                }
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
                RemoveLockScreenAndroid10Only(deviceId);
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
                CreateTempFolder(deviceId);
                BuildProp11S7 buildProp11S = new BuildProp11S7(deviceModel);
                string[] buildPropPaths = new string[]
                {
                    "default.prop",
                    "/system/product/build.prop",
                    "/system/vendor/odm/etc/build.prop",
                    "/system/build.prop",
                    "/system/system_ext/build.prop",
                    "/system/vendor/build.prop"
                };
                foreach (string buildPropPath in buildPropPaths)
                {
                    ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp11S.info);
                    ResetSEContext(buildPropPath, deviceId);
                }
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static bool SaveS9NewAndroid12DeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                CreateTempFolder(deviceId);
                BuildProp12 buildProp = new BuildProp12(deviceModel);
                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                string[] buildPropPaths = new string[]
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
                foreach (string buildPropPath in buildPropPaths)
                {
                    ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp.info);
                    RemoveBuildProp(buildPropPath, removeBuildProp.info, deviceId);
                    ResetSEContext(buildPropPath, deviceId);
                }
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
                RemoveLockScreenAndroid10Only(deviceId);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static void FixPersistentProp(string deviceId)
        {
            PullOrPushFile(FileTransferAction.PUSH, AppStoragePathService.Default.GetPath("Resources", "settings"), "/data/property/persistent_properties", deviceId);
            RunDeviceCommandNoReturn("shell chmod 600 /data/property/persistent_properties", deviceId, 5000);
        }

        public static void SetS9DeviceMAC(string deviceId, bool isFakeDeviceMac)
        {
            string wifiConfigPath = "/data/misc/wifi/WifiConfigStore.xml";
            string wifiConfigContent = RunDeviceCommand("shell cat /data/misc/wifi/WifiConfigStore.xml", deviceId);
            string value = string.Format("\"MacRandomizationSetting\" value=\"{0}\"", isFakeDeviceMac ? 1 : 0);
            string currentMacRandomizationSetting = string.Format("\\\"MacRandomizationSetting\\\" value=\\\"{0}\\\"", isFakeDeviceMac ? 1 : 0);
            string replacementMacRandomizationSetting = string.Format("\\\"MacRandomizationSetting\\\" value=\\\"{0}\\\"", (!isFakeDeviceMac) ? 1 : 0);
            int settingIndex = wifiConfigContent.IndexOf(value);
            int remainingAttempts = 10;
            while (settingIndex > 0 && remainingAttempts-- > 0)
            {
                RunDeviceCommandNoReturn(string.Concat(new string[]
                {
                    "shell \"sed -i 's|",
                    currentMacRandomizationSetting,
                    "|",
                    replacementMacRandomizationSetting,
                    "|g' ",
                    wifiConfigPath,
                    "\" "
                }), deviceId, 5000);
                settingIndex = RunDeviceCommand("shell cat /data/misc/wifi/WifiConfigStore.xml", deviceId).IndexOf(value);
            }
            ResetSEContext(wifiConfigPath, deviceId);
        }

        public static bool SavePixelDeviceInfo(string deviceId, DeviceModel deviceModel, bool isFakeSim = false, bool isFakeWifiMacAddr = false, bool isFakeDeviceMacAddr = false)
        {
            try
            {
                CreateTempFolder(deviceId);
                BuildProp11 buildProp = new BuildProp11(deviceModel);
                string[] buildPropPaths = new string[]
                {
                    "/system_root/system/product/build.prop",
                    "/system_root/system/build.prop",
                    "/system_ext/build.prop",
                    "/odm/etc/build.prop",
                    "/vendor/build.prop"
                };
                for (int i = 0; i < buildPropPaths.Length; i++)
                {
                    ReplaceBuildProp(buildPropPaths[i], buildProp.info, deviceId);
                }
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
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
                CreateTempFolder(deviceId);
                BuildProp11 buildProp = new BuildProp11(deviceModel);
                string[] buildPropPaths = new string[]
                {
                    "/default.prop",
                    "/product/etc/build.prop",
                    "/system_root/system/build.prop",
                    "/system_ext/etc/build.prop",
                    "/odm/etc/build.prop",
                    "/vendor/build.prop",
                    "/vendor/vendor_dlkm/build.prop"
                };
                for (int i = 0; i < buildPropPaths.Length; i++)
                {
                    ReplaceBuildProp(buildPropPaths[i], buildProp.info, deviceId);
                }
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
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
                CreateTempFolder(deviceId);
                BuildProp9 buildProp = new BuildProp9(deviceModel);
                string[] buildPropPaths = new string[]
                {
                    "/default.prop",
                    "/system/build.prop",
                    "/system/vendor/build.prop",
                    "/system/default.prop",
                    "/system/system/build.prop",
                    "/system/system/vendor/build.prop"
                };
                foreach (string buildPropPath in buildPropPaths)
                {
                    if (IsPathExists(deviceId, buildPropPath))
                    {
                        ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp.info);
                        ResetSEContext(buildPropPath, deviceId);
                    }
                }
                FakeInfoROM(deviceId, deviceModel, isFakeSim, isFakeWifiMacAddr, isFakeDeviceMacAddr);
                if (!string.IsNullOrWhiteSpace(deviceModel.Timezone))
                {
                    ChangeTimezoneInTWRP(deviceId, deviceModel.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(deviceModel.Language))
                {
                    ChangeLocaleInTWRP(deviceId, deviceModel.Language, deviceModel.LocaleLanguage, deviceModel.LocaleCountry);
                }
                if (isFakeWifiMacAddr)
                {
                    FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                }
                ChangeDeviceSettingInTWRP(deviceId, deviceModel, isFakeSim);
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        public static void ChangeDeviceSettingInTWRP(string deviceId, DeviceModel device, bool isFakeSim)
        {

            CreateTempFolder(deviceId);
            string remoteGlobalSettingsPath = "/data/system/users/0/settings_global.xml";
            string localGlobalSettingsPath = AppStoragePathService.Default.GetDevicePath(deviceId, "settings_global.xml");
            PullOrPushFile(FileTransferAction.PULL, remoteGlobalSettingsPath, localGlobalSettingsPath, deviceId);
            if (File.Exists(localGlobalSettingsPath))
            {
                XmlService.EditSettingsValue(localGlobalSettingsPath, "device_name", "value", device.Model);
                XmlService.EditSettingsValue(localGlobalSettingsPath, "device_name", "defaultValue", device.Model);
                XmlService.EditSettingsValue(localGlobalSettingsPath, "device_name", "package", "android");
                XmlService.AddOrEditSettingsValue(localGlobalSettingsPath, Constants.GlobalAndroidSettings.HARDWARE_SERIALNO, "value", device.SerialNo);
                XmlService.AddOrEditSettingsValue(localGlobalSettingsPath, Constants.GlobalAndroidSettings.IMEI0, "value", device.Imei);
                XmlService.AddOrEditSettingsValue(localGlobalSettingsPath, Constants.GlobalAndroidSettings.IMEI1, "value", device.Imei1);
                XmlService.AddOrEditSettingsValue(localGlobalSettingsPath, Constants.GlobalAndroidSettings.ANDROID_ID, "value", device.AndroidId);
                if (isFakeSim)
                {
                    FakeSIMInfoAdr9(device, deviceId);
                }
                else
                {
                    DeleteSIMInfoAdr9(deviceId);
                }
                PullOrPushFile(FileTransferAction.PUSH, localGlobalSettingsPath, remoteGlobalSettingsPath, deviceId);
                File.Delete(localGlobalSettingsPath);
            }
            if (!string.IsNullOrEmpty(device.AndroidId))
            {
                string remoteSecureSettingsPath = "/data/system/users/0/settings_secure.xml";
                string localSecureSettingsPath = AppStoragePathService.Default.GetDevicePath(deviceId, "settings_secure.xml");
                PullOrPushFile(FileTransferAction.PULL, remoteSecureSettingsPath, localSecureSettingsPath, deviceId);
                if (File.Exists(localSecureSettingsPath))
                {
                    XmlService.EditSettingsValue(localSecureSettingsPath, "android_id", "value", device.AndroidId);
                    XmlService.EditSettingsValue(localSecureSettingsPath, "android_id", "defaultValue", device.AndroidId);
                    XmlService.EditSettingsValue(localSecureSettingsPath, "android_id", "package", "android");
                    PullOrPushFile(FileTransferAction.PUSH, localSecureSettingsPath, remoteSecureSettingsPath, deviceId);
                    File.Delete(localSecureSettingsPath);
                }
            }

        }

        public static void FakeSIMInfoAdr9(DeviceModel device, string deviceId)
        {
            FakeSIMInfo(device, deviceId);
            string xmlPath = AppStoragePathService.Default.GetDevicePath(deviceId, "settings_global.xml");
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_NUMERIC, "value", device.SimOperatorNumeric);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_COUNTRY, "value", device.SimOperatorCountry);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_NAME, "value", device.SimOperatorName);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NUMERIC, "value", device.SimOperatorNumeric);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_COUNTRY, "value", device.SimOperatorCountry);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NAME, "value", device.SimOperatorName);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.SIM_PHONE_NUMBER, "value", device.SimPhoneNumber);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.ICCID, "value", device.ICCID);
            XmlService.AddOrEditSettingsValue(xmlPath, Constants.GlobalAndroidSettings.IMSI, "value", device.IMSI);
        }

        public static void FakeSIMInfo(DeviceModel device, string deviceId)
        {
            string miInfoPath = FindMiInfoFolder(deviceId);
            if (!IsPathExists(deviceId, miInfoPath))
            {
                miInfoPath = CreateMiInfo(device, true);
            }
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimPhoneNumber),
                "' > ",
                miInfoPath,
                "/phone_number\""
            }), deviceId, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.IMSI),
                "' > ",
                miInfoPath,
                "/imsi\""
            }), deviceId, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.ICCID),
                "' > ",
                miInfoPath,
                "/iccid\""
            }), deviceId, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimOperatorName),
                "' > ",
                miInfoPath,
                "/network_name\""
            }), deviceId, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimOperatorCountry),
                "' > ",
                miInfoPath,
                "/network_country\""
            }), deviceId, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"printf '",
                AESService.Encrypt(device.SimOperatorNumeric),
                "' > ",
                miInfoPath,
                "/network_numeric\""
            }), deviceId, 5000);
        }
        public static void DeleteSIMInfoAdr9(string deviceId)
        {
            string localGlobalSettingsPath = AppStoragePathService.Default.GetDevicePath(deviceId, "settings_global.xml");
            if (File.Exists(localGlobalSettingsPath))
            {
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_NUMERIC);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_COUNTRY);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.SIM_OPERATOR_NAME);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NUMERIC);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_COUNTRY);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.NETWORK_OPERATOR_NAME);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.SIM_PHONE_NUMBER);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.ICCID);
                XmlService.DeleteSettingsByName(localGlobalSettingsPath, Constants.GlobalAndroidSettings.IMSI);
            }
        }
        private static string GenerateMacAddressToPersistentString(string macAddress)
        {
            string result;
            try
            {
                StringBuilder stringBuilder = new StringBuilder();
                int lastMacByte = Convert.ToInt32(macAddress.Substring(macAddress.LastIndexOf(':') + 1), 16);
                for (int i = 0; i < 4; i++)
                {
                    string generatedLastByte = lastMacByte++.ToString("x2");
                    string[] macSegments = macAddress.Split(new char[]
                    {
                        ':'
                    });
                    for (int j = 0; j < macSegments.Length - 1; j++)
                    {
                        stringBuilder.Append("\\x" + macSegments[j]);
                    }
                    stringBuilder.Append("\\x" + generatedLastByte);
                }
                result = stringBuilder.ToString();
            }
            catch
            {
                result = string.Empty;
            }
            return result;
        }
        public static void FakeWifiMacAddress(string macAddress, string deviceId)
        {
            string persistentMacAddress = GenerateMacAddressToPersistentString(macAddress);
            if (!string.IsNullOrEmpty(persistentMacAddress))
            {
                RunDeviceCommand("shell \"printf '%b' '" + persistentMacAddress + "' > /persist/wlan_mac.bin\"", deviceId);
                RunDeviceCommand("shell chmod 644 /persist/wlan_mac.bin", deviceId);
            }
        }
        public static string GetSetting(string key, string deviceId)
        {
            string settingValue = RunDeviceCommand("shell settings get global " + key, deviceId).Trim();
            bool isNullSetting = settingValue.Equals("null");
            string result;
            if (isNullSetting)
            {
                result = string.Empty;
            }
            else
            {
                result = settingValue;
            }
            return result;
        }
        public static string GetInfoFromMiInfoFolder(string key, string deviceId)
        {
            string encryptedValue = RunDeviceCommand("shell cat " + key, deviceId).Trim();
            bool isNullValue = encryptedValue.Equals("null");
            string result;
            if (isNullValue)
            {
                result = string.Empty;
            }
            else
            {
                result = AESService.Decrypt(encryptedValue);
            }
            return result;
        }
        public static void RestartZygoteService(string deviceId)
        {
            RunDeviceCommandNoReturn("shell setprop ctl.restart zygote", deviceId, 5000);
        }
        public static void SetTimezone(string deviceId, string timezone)
        {
            RunDeviceCommandNoReturn("shell settings put global auto_time_zone 0", deviceId, 5000);
            Thread.Sleep(1000);
            // RunDeviceCommandNoReturn("shell service call alarm 3 s16 " + timezone, deviceId, 5000);
             RunDeviceCommandNoReturn($"shell cmd alarm set-timezone \"{timezone}\"", deviceId, 5000);
             
        }
        public static void SetLocale(string deviceId, string language, string localeLanguage, string localeCountry)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                return;
            }

            if (!TryResolveLocale(
                    language,
                    localeLanguage,
                    localeCountry,
                    out string resolvedLanguage,
                    out string resolvedCountry,
                    out string finalLocale))
            {
                return;
            }

            RunDeviceCommandNoReturn($"shell settings put system system_locales {finalLocale}", deviceId, 5000);
            RunDeviceCommandNoReturn($"shell settings put system system_locale {finalLocale}", deviceId, 5000);

            RunDeviceCommandNoReturn($"shell setprop persist.sys.language {resolvedLanguage}", deviceId, 5000);

            if (!string.IsNullOrWhiteSpace(resolvedCountry))
            {
                RunDeviceCommandNoReturn($"shell setprop persist.sys.country {resolvedCountry}", deviceId, 5000);
            }


            RunDeviceCommandNoReturn($"shell setprop persist.sys.locale {finalLocale}", deviceId, 5000);

            //thông báo hệ thống locale đã thay đổi, để một số app / service reload lại language
            RunDeviceCommandNoReturn("shell am broadcast -a android.intent.action.LOCALE_CHANGED", deviceId, 5000);
            RunDeviceCommandNoReturn("shell setprop ctl.restart zygote", deviceId, 5000);
        }

        private static bool TryResolveLocale(
            string language,
            string localeLanguage,
            string localeCountry,
            out string resolvedLanguage,
            out string resolvedCountry,
            out string finalLocale)
        {
            language = language?.Trim() ?? string.Empty;
            resolvedLanguage = localeLanguage?.Trim().ToLowerInvariant() ?? string.Empty;
            resolvedCountry = localeCountry?.Trim().ToUpperInvariant() ?? string.Empty;
            finalLocale = string.Empty;

            if (string.IsNullOrWhiteSpace(language))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(resolvedLanguage) ||
                string.IsNullOrWhiteSpace(resolvedCountry))
            {
                string[] parts = language.Split(
                    new[] { '-', '_' },
                    StringSplitOptions.RemoveEmptyEntries
                );

                if (string.IsNullOrWhiteSpace(resolvedLanguage) && parts.Length > 0)
                {
                    resolvedLanguage = parts[0].Trim().ToLowerInvariant();
                }

                if (string.IsNullOrWhiteSpace(resolvedCountry) && parts.Length > 1)
                {
                    resolvedCountry = parts[1].Trim().ToUpperInvariant();
                }
            }

            if (string.IsNullOrWhiteSpace(resolvedLanguage))
            {
                return false;
            }

            finalLocale = string.IsNullOrWhiteSpace(resolvedCountry)
                ? resolvedLanguage
                : $"{resolvedLanguage}-{resolvedCountry}";
            return true;
        }

        public static void SetScreenLock(string deviceId, bool unLock)
        {
            RunDeviceCommandNoReturn("shell locksettings set-disabled " + unLock.ToString(), deviceId, 5000);
        }

        public static bool UninstallPackage(string package, string deviceId)
        {
            bool hasPackageName = !string.IsNullOrEmpty(package);
            return hasPackageName && RunDeviceCommand("shell pm uninstall " + package, deviceId).Contains("Success");
        }

        public static bool InstallPackages(string[] apkFilePaths, string deviceId)
        {
            foreach (string apkFilePath in apkFilePaths)
            {
                if (!string.IsNullOrEmpty(apkFilePath) && File.Exists(apkFilePath))
                {
                    RunDeviceCommand("install \"" + apkFilePath + "\"", deviceId);
                }
            }
            return true;
        }

        public static bool InstallApk(string apkFilePath, string deviceId)
        {
            string result = RunDeviceCommand(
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

        public static string GetNotificationDump(string deviceId)
        {
            return RunDeviceCommand("shell dumpsys notification --noredact", deviceId);
        }

        public static void UninstallPackageInTWRP(string package, string deviceId, int version = 10)
        {
            if (!string.IsNullOrEmpty(package))
            {
                RunDeviceCommandNoReturn("shell rm -rf /data/app/" + package + "*", deviceId, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /data/data/" + package + "*", deviceId, 5000);
                DeleteDataUserApp(deviceId, package, version);
            }
        }

        public static void ChangeHttpProxy(string IP, string deviceId)
        {
            RunDeviceCommandNoReturn("shell settings put global http_proxy " + IP, deviceId, 5000);
        }

        public static void ChangeCpidngSocks(string socks, string deviceId, bool offWifi = false)
        {
            if (offWifi)
            {
                SetWifiState(false, deviceId);
                Thread.Sleep(100);
            }
            RunDeviceCommandNoReturn("shell am start -S -n org.cpidng.production/.MainActivity --es cpidngsocks " + socks, deviceId, 5000);
            ScriptOperatorService.TouchByText("org.cpidng.production:id/switch_action_button", deviceId);
            ScriptOperatorService.TouchByTextOnlyOne("OK", deviceId);
            if (offWifi)
            {
                SetWifiState(true, deviceId);
            }
        }

        public static void OpenLink(string url, string deviceIP)
        {
            RunDeviceCommandNoReturn(string.Format("shell am start -a android.intent.action.VIEW -d \"{0}\"", string.Join("\\&", url.Split(new char[]
            {
                '&'
            }, StringSplitOptions.RemoveEmptyEntries))), deviceIP, 5000);
        }

        public static void BackUpInTWRP(DeviceModel device, string folderPath = "", string fileName = "", string[]? list3rdPackages = null)
        {
            string deviceId = device.DeviceId;
            int originOS = device.OriginOS;
            RemoveBeforeBackup(deviceId);
            RunDeviceCommandNoReturn("shell mkdir /data/backup", deviceId, 5000);
            string thirdPartyBackupPaths = string.Empty;
            if (list3rdPackages is not null)
            {
                foreach (string packageName in list3rdPackages)
                {
                    thirdPartyBackupPaths = thirdPartyBackupPaths + " " + (string.Empty + " /data/data/" + packageName + " /data/user_de/0/" + packageName + " /sdcard/Android/data/" + packageName + " /data/misc/profiles/cur/0/" + packageName + " /data/misc/profiles/ref/" + packageName);
                }
            }
            string baseBackupPaths;
            switch (originOS)
            {
                case 9:
                    baseBackupPaths = Constants.BackUpFolderList.GetListBackUpFolderAndroid9();
                    break;
                case 10:
                    baseBackupPaths = Constants.BackUpFolderList.GetListBackUpFolderAndroid10();
                    break;
                case 11:
                    baseBackupPaths = Constants.BackUpFolderList.GetListBackUpFolderAndroid11();
                    break;
                default:
                    baseBackupPaths = Constants.BackUpFolderList.GetListBackUpFolderAndroid12();
                    break;
            }
            string allBackupPaths = baseBackupPaths + " " + thirdPartyBackupPaths;
            if (originOS != 11)
            {
                PullOrPushFile(FileTransferAction.PUSH, AppStoragePathService.Default.GetPath("Resources", "data"), "/sbin/toybox", deviceId);
                Thread.Sleep(100);
                RunDeviceCommandNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
                Thread.Sleep(100);
                RunDeviceCommandNoReturn(string.Concat(new string[]
                {
                    "shell toybox tar -zcvf /data/backup/",
                    fileName,
                    ".tar.gz ",
                    allBackupPaths,
                    "  "
                }), deviceId, -1);
            }
            else
            {
                if (originOS == 11)
                {
                    RunDeviceCommandNoReturn(string.Concat(new string[]
                    {
                        "shell tar -zcvf /data/backup/",
                        fileName,
                        ".tar.gz ",
                        allBackupPaths,
                        "  "
                    }), deviceId, -1);
                }
            }
            if (originOS != 10)
            {
            }
            FileTransferAction action = FileTransferAction.PULL;
            string destinationPath = Path.Combine(folderPath, fileName + ".mcbk");
            PullOrPushFile(action, "/data/backup/" + fileName + ".tar.gz", destinationPath, deviceId);
            RunDeviceCommandNoReturn("shell rm -rf /data/backup/" + fileName + ".tar.gz ", deviceId, 5000);
        }

        public static void BackUpFullInTWRP(DeviceModel device, string folderPath = "", string fileName = "")
        {
            string deviceId = device.DeviceId;
            int originOS = device.OriginOS;
            RemoveBeforeBackup(deviceId);
            if (originOS != 11)
            {
                PullOrPushFile(FileTransferAction.PUSH, AppStoragePathService.Default.GetPath("Resources", "data"), "/sbin/toybox", deviceId);
                Thread.Sleep(100);
                RunDeviceCommandNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
                Thread.Sleep(100);
            }
            string miInfoPath = FindMiInfoFolder(deviceId);
            if (!string.IsNullOrEmpty(miInfoPath))
            {
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
                RunDeviceCommandNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
                RunDeviceCommand("shell cp -r " + miInfoPath + " /sdcard/info", deviceId);
                RunDeviceCommandNoReturn(string.Format("shell tar -zcvf /sdcard/info.tar.gz /sdcard/info", fileName), deviceId, -1);
                PullOrPushFile(FileTransferAction.PULL, "/sdcard/info.tar.gz", Path.Combine(folderPath, "info.rar"), deviceId);
            }
            RunDeviceCommand("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            RunDeviceCommand("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            RunDeviceCommand("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            RunDeviceCommand("shell twrp backup D BackupFull", deviceId);
            Thread.Sleep(1000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            Thread.Sleep(100);
            RunDeviceCommand("shell cp -r /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull /sdcard/", deviceId);
            if (!IsPathExists(deviceId, "/sdcard/BackupFull"))
            {
                RunDeviceCommand("shell cp -r /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull /sdcard/", deviceId);
            }
            RunDeviceCommand("shell rm -rf /sdcard/TWRP/BACKUPS/" + deviceId + "/BackupFull", deviceId);
            RunDeviceCommandNoReturn("shell tar -zcvf \"/sdcard/" + fileName + ".tar.gz\" \"/sdcard/BackupFull\"", deviceId, -1);
            Thread.Sleep(300);
            FileTransferAction action = FileTransferAction.PULL;
            string destinationPath = Path.Combine(folderPath, fileName + ".mcbk");
            PullOrPushFile(action, "/sdcard/" + fileName + ".tar.gz", destinationPath, deviceId);
            RunDeviceCommandNoReturn("shell rm -rf /data/backup/*", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/info", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/info.tar.gz", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/" + fileName + ".tar.gz", deviceId, 5000);
        }

        private static void RemoveBeforeBackup(string deviceId)
        {
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/syncmanager-log/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/usagestats/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/procstats/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/netstats/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/dropbox/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/graphicsstats/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/data/com.android.vending/cache/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/data/com.android.vending/code_cache\"", deviceId, 5000);
        }

        public static DeviceModel? RestoreInTWRP(DeviceModel device, string[] cusPackagesFromDescriptionFile, string fileBackUpPathIncludeName, bool deepClean, string lat = "", string lon = "")
        {
            DeviceModel? deviceModel = null;
            string deviceId = device.DeviceId;
            DeleteMiInfo(deviceId);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system_de/0/* /data/system_ce/0/*\"", deviceId, 5000);
            PullOrPushFile(FileTransferAction.PUSH, AppStoragePathService.Default.GetPath("Resources", "data"), "/sbin/toybox", deviceId);
            Thread.Sleep(100);
            RunDeviceCommandNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
            Thread.Sleep(100);
            List<DeviceModel.UID3rdPackage> uidofCurrent3rdPackage = GetUIDOfCurrent3rdPackage(cusPackagesFromDescriptionFile, device.OriginOS, deviceId);
            CleanGMSPackagesAndAccounts(deviceId, device.OriginOS, string.Empty, deepClean);
            WipePackagesInTWRPAfterChangeInfo(LoadConfigForCurrentDevices(deviceId).Wipe_Packages, deviceId);
            if (cusPackagesFromDescriptionFile is { Length: > 0 })
            {
                WipePackagesInTWRPAfterChangeInfo(cusPackagesFromDescriptionFile, deviceId);
            }
            string fileName = Path.GetFileName(fileBackUpPathIncludeName);
            fileName.Replace(".mcbk", "");
            string archiveFileName = fileName.Replace(".omcbk", "") + ".tar.gz";
            PullOrPushFile(FileTransferAction.PUSH, fileBackUpPathIncludeName, "/data/backup/" + archiveFileName, deviceId);
            if (device.PhoneType == PhoneType.XiaoMiA1)
            {
                RunDeviceCommandNoReturn("shell toybox tar -xvf /data/backup/" + archiveFileName + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid9(), deviceId, -1);
            }
            else
            {
                if (device.PhoneType == PhoneType.XiaoMiA1New)
                {
                    RunDeviceCommandNoReturn("shell toybox tar -xvf /data/backup/" + archiveFileName + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid10(), deviceId, -1);
                }
                else
                {
                    if (device.PhoneType == PhoneType.SamsungS9)
                    {
                        RunDeviceCommandNoReturn("shell toybox tar -xvf /data/backup/" + archiveFileName + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid10(), deviceId, -1);
                    }
                    else
                    {
                        if (device.PhoneType == PhoneType.SamsungS9New)
                        {
                            RunDeviceCommandNoReturn("shell toybox tar -xvf /data/backup/" + archiveFileName + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid12(), deviceId, -1);
                        }
                        else
                        {
                            if (device.PhoneType > PhoneType.Unknow)
                            {
                                RunDeviceCommandNoReturn("shell tar -xvf /data/backup/" + archiveFileName + " " + Constants.BackUpFolderList.GetListExcludeFolderExtractAndroid11(), deviceId, -1);
                            }
                        }
                    }
                }
            }
            string miInfoPath = FindMiInfoFolder(deviceId);
            if (!string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon))
            {
                RemoveFile(miInfoPath + "/latitude", deviceId);
                RemoveFile(miInfoPath + "/longitude", deviceId);
                RunDeviceCommandNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lat),
                    "' > ",
                    miInfoPath,
                    "/latitude\""
                }), deviceId, 5000);
                RunDeviceCommandNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lon),
                    "' > ",
                    miInfoPath,
                    "/longitude\""
                }), deviceId, 5000);
            }
            if (!string.IsNullOrEmpty(miInfoPath))
            {
                deviceModel = GetDeviceModelFromMiInfoFolder(deviceId);
                if (deviceModel != null)
                {
                    if (device.PhoneType == PhoneType.XiaoMiA1)
                    {
                        string[] a1BuildPropPaths = new string[]
                        {
                            "/default.prop",
                            "/system/build.prop",
                            "/system/vendor/build.prop",
                            "/system/default.prop",
                            "/system/system/build.prop",
                            "/system/system/vendor/build.prop"
                        };
                        BuildProp9 buildProp = new BuildProp9(deviceModel!);
                        string[] a1BuildPropPathsToProcess = a1BuildPropPaths;
                        foreach (string buildPropPath in a1BuildPropPathsToProcess)
                        {
                            if (IsPathExists(deviceId, buildPropPath))
                            {
                                ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp.info);
                                ResetSEContext(buildPropPath, deviceId);
                            }
                        }
                        if (!string.IsNullOrEmpty(deviceModel!.PhoneMacAddress))
                        {
                            FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                        }
                    }
                    else
                    {
                        if (device.PhoneType == PhoneType.XiaoMiA1New)
                        {
                            BuildProp10A1 buildProp10A = new BuildProp10A1(deviceModel!);
                            string[] a1Android10BuildPropPaths = new string[]
                            {
                                "default.prop",
                                "/system/product/build.prop",
                                "/system/vendor/odm/etc/build.prop",
                                "/system/build.prop",
                                "/system/vendor/build.prop"
                            };
                            foreach (string buildPropPath in a1Android10BuildPropPaths)
                            {
                                ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp10A.info);
                                ResetSEContext(buildPropPath, deviceId);
                            }
                            if (!string.IsNullOrEmpty(deviceModel!.PhoneMacAddress))
                            {
                                FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                            }
                            SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel.PhoneMacAddress));
                        }
                        else
                        {
                            if (device.PhoneType == PhoneType.SamsungS9)
                            {
                                BuildProp10 buildProp2 = new BuildProp10(deviceModel!);
                                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                                string[] s9BuildPropPaths = new string[]
                                {
                                    "default.prop",
                                    "/system/product/build.prop",
                                    "/vendor/odm/etc/build.prop",
                                    "/system/build.prop",
                                    "/vendor/build.prop"
                                };
                                foreach (string buildPropPath in s9BuildPropPaths)
                                {
                                    ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp2.info);
                                    RemoveBuildProp(buildPropPath, removeBuildProp.info, deviceId);
                                    ResetSEContext(buildPropPath, deviceId);
                                }
                                SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel!.PhoneMacAddress));
                            }
                            else
                            {
                                if (device.PhoneType == PhoneType.SamsungS9New)
                                {
                                    BuildProp12 buildProp3 = new BuildProp12(deviceModel!);
                                    RemoveBuildProp10 removeBuildProp2 = new RemoveBuildProp10();
                                    string[] s9Android12BuildPropPaths = new string[]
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
                                    foreach (string buildPropPath in s9Android12BuildPropPaths)
                                    {
                                        ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp3.info);
                                        RemoveBuildProp(buildPropPath, removeBuildProp2.info, deviceId);
                                        ResetSEContext(buildPropPath, deviceId);
                                    }
                                }
                                else
                                {
                                    if (device.OriginOS == 11)
                                    {
                                        BuildProp11 buildProp4 = new BuildProp11(deviceModel!);
                                        string[] android11BuildPropPaths = new string[]
                                        {
                                            "/system_root/system/product/build.prop",
                                            "/system_root/system/build.prop",
                                            "/system_ext/build.prop",
                                            "/odm/etc/build.prop",
                                            "/vendor/build.prop"
                                        };
                                        foreach (string buildPropPath in android11BuildPropPaths)
                                        {
                                            ReplaceBuildProp(buildPropPath, buildProp4.info, deviceId);
                                            ResetSEContext(buildPropPath, deviceId);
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
                if (!string.IsNullOrEmpty(uid3rdPackage.PackageName) && !string.IsNullOrEmpty(uid3rdPackage.UID))
                {
                    SetOwnerIDApp(uid3rdPackage.UID, uid3rdPackage.PackageName, deviceId);
                }
            }
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/users/0/runtime-permissions* /data/system/users/0/wallpaper* /data/data/com.android.vending/cache/* /data/data/com.android.vending/code_cache/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /data/backup/" + archiveFileName, deviceId, 5000);
            return deviceModel;
        }

        public static DeviceModel? RestoreFullInTWRP(DeviceModel device, string fileBackUpPathIncludeName, bool deepClean, string lat = "", string lon = "")
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            DeviceModel? deviceModel = null;
            string deviceId = device.DeviceId;
            DeleteMiInfo(deviceId);
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system_de/0/* /data/system_ce/0/*\"", deviceId, 5000);
            PullOrPushFile(FileTransferAction.PUSH, AppStoragePathService.Default.GetPath("Resources", "data"), "/sbin/toybox", deviceId);
            Thread.Sleep(100);
            RunDeviceCommandNoReturn("shell chmod 777 /sbin/toybox", deviceId, 5000);
            Thread.Sleep(100);
            CleanGMSPackagesAndAccounts(deviceId, device.OriginOS, string.Empty, deepClean);
            WipePackagesInTWRPAfterChangeInfo(LoadConfigForCurrentDevices(deviceId).Wipe_Packages, deviceId);
            string archiveFileName = Path.GetFileName(fileBackUpPathIncludeName).Replace(".mcbk", "").Replace(".omcbk", "") + ".tar.gz";
            string sourcePath = Path.Combine(Path.GetDirectoryName(fileBackUpPathIncludeName) ?? string.Empty, "info.rar");
            PullOrPushFile(FileTransferAction.PUSH, fileBackUpPathIncludeName, "/sdcard/" + archiveFileName, deviceId);
            PullOrPushFile(FileTransferAction.PUSH, sourcePath, "/sdcard/info.tar.gz", deviceId);
            RunDeviceCommandNoReturn("shell tar -xvf /sdcard/" + archiveFileName, deviceId, -1);
            RunDeviceCommandNoReturn("shell tar -xvf /sdcard/info.tar.gz", deviceId, -1);
            RunDeviceCommandNoReturn("shell twrp restore /sdcard/BackupFull", deviceId, -1);
            MountFolderBeforeChange(deviceId, true);
            string miInfoPath = CreateMiInfo(device, true);
            if (!string.IsNullOrEmpty(lat) && !string.IsNullOrEmpty(lon))
            {
                RemoveFile(miInfoPath + "/latitude", deviceId);
                RemoveFile(miInfoPath + "/longitude", deviceId);
                RunDeviceCommandNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lat),
                    "' > ",
                    miInfoPath,
                    "/latitude\""
                }), deviceId, 5000);
                RunDeviceCommandNoReturn(string.Concat(new string[]
                {
                    "shell \"printf '",
                    AESService.Encrypt(lon),
                    "' > ",
                    miInfoPath,
                    "/longitude\""
                }), deviceId, 5000);
            }
            RunDeviceCommand("shell cp -r /sdcard/info/* " + miInfoPath, deviceId);
            if (!string.IsNullOrEmpty(miInfoPath))
            {
                deviceModel = GetDeviceModelFromMiInfoFolder(deviceId);
                if (deviceModel != null)
                {
                    if (device.PhoneType == PhoneType.XiaoMiA1)
                    {
                        string[] a1BuildPropPaths = new string[]
                        {
                            "/default.prop",
                            "/system/build.prop",
                            "/system/vendor/build.prop",
                            "/system/default.prop",
                            "/system/system/build.prop",
                            "/system/system/vendor/build.prop"
                        };
                        BuildProp9 buildProp = new BuildProp9(deviceModel!);
                        string[] a1BuildPropPathsToProcess = a1BuildPropPaths;
                        foreach (string buildPropPath in a1BuildPropPathsToProcess)
                        {
                            if (IsPathExists(deviceId, buildPropPath))
                            {
                                ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp.info);
                                ResetSEContext(buildPropPath, deviceId);
                            }
                        }
                        if (!string.IsNullOrEmpty(deviceModel!.PhoneMacAddress))
                        {
                            FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                        }
                    }
                    else
                    {
                        if (device.PhoneType == PhoneType.XiaoMiA1New)
                        {
                            BuildProp10A1 buildProp10A = new BuildProp10A1(deviceModel!);
                            string[] a1Android10BuildPropPaths = new string[]
                            {
                                "default.prop",
                                "/system/product/build.prop",
                                "/system/vendor/odm/etc/build.prop",
                                "/system/build.prop",
                                "/system/vendor/build.prop"
                            };
                            foreach (string buildPropPath in a1Android10BuildPropPaths)
                            {
                                ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp10A.info);
                                ResetSEContext(buildPropPath, deviceId);
                            }
                            if (!string.IsNullOrEmpty(deviceModel!.PhoneMacAddress))
                            {
                                FakeWifiMacAddress(deviceModel.PhoneMacAddress, deviceId);
                            }
                            SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel.PhoneMacAddress));
                        }
                        else
                        {
                            if (device.PhoneType == PhoneType.SamsungS9)
                            {
                                BuildProp10 buildProp2 = new BuildProp10(deviceModel!);
                                RemoveBuildProp10 removeBuildProp = new RemoveBuildProp10();
                                string[] s9BuildPropPaths = new string[]
                                {
                                    "default.prop",
                                    "/system/product/build.prop",
                                    "/vendor/odm/etc/build.prop",
                                    "/system/build.prop",
                                    "/vendor/build.prop"
                                };
                                foreach (string buildPropPath in s9BuildPropPaths)
                                {
                                    ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp2.info);
                                    RemoveBuildProp(buildPropPath, removeBuildProp.info, deviceId);
                                    ResetSEContext(buildPropPath, deviceId);
                                }
                                SetS9DeviceMAC(deviceId, !string.IsNullOrEmpty(deviceModel!.PhoneMacAddress));
                            }
                            else
                            {
                                if (device.PhoneType == PhoneType.SamsungS9New)
                                {
                                    BuildProp12 buildProp3 = new BuildProp12(deviceModel!);
                                    RemoveBuildProp10 removeBuildProp2 = new RemoveBuildProp10();
                                    string[] s9Android12BuildPropPaths = new string[]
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
                                    foreach (string buildPropPath in s9Android12BuildPropPaths)
                                    {
                                        ChangeBuildPropInTWRP(deviceId, buildPropPath, buildProp3.info);
                                        RemoveBuildProp(buildPropPath, removeBuildProp2.info, deviceId);
                                        ResetSEContext(buildPropPath, deviceId);
                                    }
                                }
                                else
                                {
                                    if (device.OriginOS == 11)
                                    {
                                        BuildProp11 buildProp4 = new BuildProp11(deviceModel!);
                                        string[] android11BuildPropPaths = new string[]
                                        {
                                            "/system_root/system/product/build.prop",
                                            "/system_root/system/build.prop",
                                            "/system_ext/build.prop",
                                            "/odm/etc/build.prop",
                                            "/vendor/build.prop"
                                        };
                                        foreach (string buildPropPath in android11BuildPropPaths)
                                        {
                                            ReplaceBuildProp(buildPropPath, buildProp4.info, deviceId);
                                            ResetSEContext(buildPropPath, deviceId);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            RunDeviceCommandNoReturn("shell \"rm -rf /data/system/users/0/runtime-permissions* /data/system/users/0/wallpaper* /data/data/com.android.vending/cache/* /data/data/com.android.vending/code_cache/*\"", deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/" + archiveFileName, deviceId, 5000);
            RunDeviceCommandNoReturn("shell rm -rf /sdcard/BackupFull", deviceId, 5000);
            stopwatch.Stop();
            Console.WriteLine("time: {0}s", stopwatch.Elapsed.TotalSeconds);
            return deviceModel;
        }

        private static DeviceConfigModel LoadConfigForCurrentDevices(string serial)
        {
            string path = AppStoragePathService.Default.GetUserProfilePath("MiChanger", "config", "configs.json");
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
            string localeValue = RunDeviceCommand("shell getprop persist.sys.locale", deviceId);
            bool hasLocale = !string.IsNullOrEmpty(localeValue);
            string result;
            if (hasLocale)
            {
                result = localeValue.Trim().Split(new char[]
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
            List<DeviceModel.UID3rdPackage> packageUids = new List<DeviceModel.UID3rdPackage>();
            list3rdPackages = list3rdPackages.Concat(new string[]
            {
                "com.google.android.gms",
                "com.google.android.gsf",
                "com.android.vending"
            }).ToArray<string>();
            try
            {
                string[] packagesToInspect = list3rdPackages;
                foreach (string packageName in packagesToInspect)
                {
                    if (!string.IsNullOrEmpty(packageName))
                    {
                        DeviceModel.UID3rdPackage uid3rdPackage = new DeviceModel.UID3rdPackage();
                        uid3rdPackage.PackageName = packageName;
                        uid3rdPackage.UID = GetOwnerIDFile("/data/data/" + packageName, deviceId);
                        if (!string.IsNullOrEmpty(uid3rdPackage.UID))
                        {
                            packageUids.Add(uid3rdPackage);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return packageUids;
        }

        private static string GetOwnerIDFile(string path, string deviceIP)
        {
            string result;
            try
            {
                string statOutput = RunDeviceCommand("shell stat -c '%u%' " + path, deviceIP);
                if (!string.IsNullOrEmpty(statOutput))
                {
                    result = Regex.Match(statOutput, "\\d+").Value;
                }
                else
                {
                    result = Regex.Match(RunDeviceCommand("shell toybox stat -c '%u%' " + path, deviceIP), "\\d+").Value;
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
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                ":",
                ownerID,
                " /data/data/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /sdcard/Android/data/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /sdcard/Android/obb/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /data/misc/profiles/cur/0/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /data/misc/profiles/ref/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
            {
                "shell \"chown -R ",
                ownerID,
                " /data/user_de/0/",
                packageName,
                "/\""
            }), deviceIP, 5000);
            RunDeviceCommandNoReturn(string.Concat(new string[]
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
            if (!string.IsNullOrEmpty(packageName))
            {
                RunDeviceCommandNoReturn("shell pm clear " + packageName, deviceId, 5000);
            }
        }

        public static void ClearPackages(string[] packageNames, string deviceId)
        {
            foreach (string packageName in packageNames)
            {
                if (!string.IsNullOrEmpty(packageName))
                {
                    RunDeviceCommandNoReturn("shell pm clear " + packageName, deviceId, 5000);
                }
            }
        }

        public static void CleanPackageTWRP(string packageName, string deviceId)
        {
            if (!string.IsNullOrEmpty(packageName))
            {
                RunDeviceCommandNoReturn("shell \"rm -rf /data/data/" + packageName + "\"", deviceId, 5000);
                RunDeviceCommandNoReturn("shell \"rm -rf /data/user_de/0/" + packageName + "\"", deviceId, 5000);
                RunDeviceCommandNoReturn("shell \"rm -rf /data/user/0/" + packageName + "\"", deviceId, 5000);
                RunDeviceCommandNoReturn("shell \"rm -rf /sdcard/Android/data/" + packageName + "\"", deviceId, 5000);
                RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/ref/" + packageName + "\"", deviceId, 5000);
                RunDeviceCommandNoReturn("shell \"rm -rf /data/misc/profiles/cur/0/" + packageName + "\"", deviceId, 5000);
            }
        }

        public static void Shutdown()
        {
            RunAdbCommand("kill-server", 0);
        }

        public static void ScreenCapture(string deviceId)
        {
            string captureDirectory = AppStoragePathService.Default.GetDirectoryPath("capture");
            if (!Directory.Exists(captureDirectory))
            {
                Directory.CreateDirectory(captureDirectory);
            }
            RunDeviceCommandNoReturn("shell screencap /mnt/sdcard/screencap.png", deviceId, 5000);
            RunDeviceCommandNoReturn(string.Format("pull /mnt/sdcard/screencap.png {0}\\screencap-{1}.png", captureDirectory, DateTime.Now.ToString("yyyy-MM-dd_HH-mm_ss")), deviceId, 5000);
            RemoveFile("/mnt/sdcard/screencap.png", deviceId);
        }

        public static void RemoveFile(string source, string deviceIP)
        {
            RunDeviceCommandNoReturn("shell \"rm -rf " + source + "\"", deviceIP, 5000);
        }

        public static void ClearGmail(string deviceId)
        {
            RemoveFile("/data/system/graphicsstats/*", deviceId);
            RemoveFile("/data/system/dropbox/*", deviceId);
            RemoveFile("/data/system/netstats/*", deviceId);
            RemoveFile("/data/system/procstats/*", deviceId);
            RemoveFile("/data/system/usagestats/*", deviceId);
            RemoveFile("/data/system/syncmanager-log/*", deviceId);
            RemoveFile("/data/system/log-files.xml", deviceId);
            RemoveFile("/data/system/last-header.txt", deviceId);
            RemoveFile("/data/system/last-fstrim", deviceId);
            RemoveFile("/data/system/entropy.dat", deviceId);
            RemoveFile("/data/system/appops.xml", deviceId);
            RemoveFile("/data/system/cachequota.xml", deviceId);
            RemoveFile("/data/system/device_policies.xml", deviceId);
            RemoveFile("/data/system/diskstats_cache.json", deviceId);
            RemoveFile("/data/system/job", deviceId);
            RemoveFile("/data/system/notification_log*", deviceId);
            RemoveFile("/data/system/profiles.xml", deviceId);
            RemoveFile("/data/system/slice", deviceId);
            RemoveFile("/data/system/sync", deviceId);
            RemoveFile("/data/system/watchlist*", deviceId);
            RemoveFile("/data/system/uiderrors.txt", deviceId);
            RemoveFile("/data/system/users/0/registered_services", deviceId);
            RemoveFile("/data/local/*", deviceId);
            RemoveFile("/data/drm", deviceId);
            RemoveFile("/data/anr", deviceId);
            RemoveFile("/data/backup", deviceId);
            RemoveFile("/data/system_ce/0/accounts*", deviceId);
            RemoveFile("/data/system_ce/0/recent*", deviceId);
            RemoveFile("/data/system_de/0/accounts*", deviceId);
            RemoveFile("/data/system/users/0/settings_ssaid.xml", deviceId);
            RemoveFile("/data/tombstones", deviceId);
            RemoveFile("/data/system_de/0/persisted_taskIds.txt", deviceId);
        }

        public static PhoneType GetPhoneType(string deviceId, DeviceStatus status)
        {
            if (status == DeviceStatus.Online)
            {
                string phoneTypeCode = RunDeviceCommand("shell getprop dev.cpidng.type", deviceId)
                    .Replace("\n", string.Empty)
                    .Replace("\r", string.Empty);

                if (!string.IsNullOrEmpty(phoneTypeCode))
                {
                    switch (phoneTypeCode)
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
                    string otaCertificatesContent = RunDeviceCommand("shell cat /system/etc/security/otacerts.zip", deviceId);

                    if (!string.IsNullOrEmpty(otaCertificatesContent) && otaCertificatesContent.Contains("tissot-certs22/releasekey.x509.pem"))
                    {
                        return PhoneType.XiaoMiA1;
                    }
                }
            }

            if (status == DeviceStatus.Recovery)
            {
                RunDeviceCommandNoReturn("shell twrp mount /system", deviceId, 5000);
                RunDeviceCommandNoReturn("shell mount -o remount,rw \"/system_root\"", deviceId, 5000);

                string typeFromProp = GetTypeFromProp(
                    RunDeviceCommand("shell cat /system_root/system/etc/prop.default", deviceId)
                );

                if (string.IsNullOrEmpty(typeFromProp))
                {
                    typeFromProp = GetTypeFromProp(
                        RunDeviceCommand("shell cat /system/build.prop", deviceId)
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
                    string recoveryOtaCertificatesContent = RunDeviceCommand("shell cat /system/system/etc/security/otacerts.zip", deviceId);

                    if (!string.IsNullOrEmpty(recoveryOtaCertificatesContent) && recoveryOtaCertificatesContent.Contains("tissot-certs22/releasekey.x509.pem"))
                    {
                        return PhoneType.XiaoMiA1;
                    }
                }
            }

            return PhoneType.Unknow;
        }

        public static PhoneType GetPhoneTypeV2(string deviceId, DeviceStatus status)
        {
            string fontTypeMarker = RunDeviceCommand("shell cat system/fonts/NotoSerifNyiakengPuachueAzu-VF.ttf", deviceId)
                .Replace("\n", string.Empty)
                .Replace("\r", string.Empty);

            if (string.IsNullOrEmpty(fontTypeMarker) && deviceId.Length == 12)
            {
                return GetPhoneTypeForA110(deviceId, status);
            }

            switch (fontTypeMarker)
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
                string phoneTypeCode = RunDeviceCommand("shell getprop dev.cpidng.type", deviceId)
                    .Replace("\n", string.Empty)
                    .Replace("\r", string.Empty);

                if (!string.IsNullOrEmpty(phoneTypeCode) && phoneTypeCode.Equals("a1_adr10_new"))
                {
                    return PhoneType.XiaoMiA1New;
                }
            }

            if (status == DeviceStatus.Recovery)
            {
                RunDeviceCommandNoReturn("shell twrp mount /system", deviceId, 5000);

                string typeFromProp = GetTypeFromProp(
                    RunDeviceCommand("shell cat /system_root/default.prop", deviceId)
                );

                if (!string.IsNullOrEmpty(typeFromProp) && typeFromProp.Equals("a1_adr10_new"))
                {
                    return PhoneType.XiaoMiA1New;
                }
            }

            return PhoneType.Unknow;
        }
        private static string GetTypeFromProp(string props)
        {
            string[] propertyLines = props.Split(new char[]
            {
                '\n'
            });
            if (propertyLines.Length != 0)
            {
                string[] propertyLinesToInspect = propertyLines;
                foreach (string propertyLine in propertyLinesToInspect)
                {
                    if (propertyLine.StartsWith("dev.cpidng.type"))
                    {
                        return propertyLine.Split(new char[]
                        {
                            '='
                        })[1].Trim();
                    }
                }
            }
            return string.Empty;
        }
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
        private static string GetDecryptInfoFromMiInfo(string path, string deviceId)
        {
            string result;
            try
            {
                string encryptedValue = RunDeviceCommand(" shell cat " + path, deviceId);
                if (string.IsNullOrEmpty(encryptedValue))
                {
                    result = string.Empty;
                }
                else
                {
                    result = AESService.Decrypt(encryptedValue);
                }
            }
            catch (Exception)
            {
                result = string.Empty;
            }
            return result;
        }
        public static DeviceModel? GetDeviceModelFromMiInfoFolder(string deviceId)
        {
            DeviceModel deviceModel = new DeviceModel();
            DeviceModel deviceModel2 = deviceModel;
            deviceModel.SerialNo = deviceId;
            deviceModel2.DeviceId = deviceId;
            string miInfoPath = FindMiInfoFolder(deviceId);
            bool hasMiInfoFolder = !string.IsNullOrEmpty(miInfoPath) && IsPathExists(deviceId, miInfoPath);
            DeviceModel? result;
            if (hasMiInfoFolder)
            {
                try
                {
                    deviceModel.PhoneMacAddress = GetDecryptInfoFromMiInfo(miInfoPath + "/mac_address", deviceId);
                    deviceModel.WifiMacAddress = GetDecryptInfoFromMiInfo(miInfoPath + "/wifi_mac_address", deviceId);
                    deviceModel.BSSID = GetDecryptInfoFromMiInfo(miInfoPath + "/bssid", deviceId);
                    deviceModel.WifiSSID = GetDecryptInfoFromMiInfo(miInfoPath + "/ssid", deviceId);
                    deviceModel.AndroidId = GetDecryptInfoFromMiInfo(miInfoPath + "/android_id", deviceId);
                    deviceModel.Imei = GetDecryptInfoFromMiInfo(miInfoPath + "/imei0", deviceId);
                    deviceModel.Imei1 = GetDecryptInfoFromMiInfo(miInfoPath + "/imei1", deviceId);
                    deviceModel.BuildDescription = GetDecryptInfoFromMiInfo(miInfoPath + "/description", deviceId);
                    deviceModel.Bootloader = GetDecryptInfoFromMiInfo(miInfoPath + "/bootloader", deviceId);
                    deviceModel.Model = GetDecryptInfoFromMiInfo(miInfoPath + "/model", deviceId);
                    deviceModel.Manufacturer = GetDecryptInfoFromMiInfo(miInfoPath + "/manufacturer", deviceId);
                    deviceModel.Brand = GetDecryptInfoFromMiInfo(miInfoPath + "/brand", deviceId);
                    deviceModel.Hardware = GetDecryptInfoFromMiInfo(miInfoPath + "/hardware", deviceId);
                    deviceModel.Baseband = GetDecryptInfoFromMiInfo(miInfoPath + "/baseband", deviceId);
                    deviceModel.Platform = GetDecryptInfoFromMiInfo(miInfoPath + "/platform", deviceId);
                    deviceModel.BuildIncremental = GetDecryptInfoFromMiInfo(miInfoPath + "/incremental", deviceId);
                    deviceModel.Board = GetDecryptInfoFromMiInfo(miInfoPath + "/board", deviceId);
                    deviceModel.Product = GetDecryptInfoFromMiInfo(miInfoPath + "/product", deviceId);
                    deviceModel.Code = GetDecryptInfoFromMiInfo(miInfoPath + "/code", deviceId);
                    deviceModel.BuildDate = GetDecryptInfoFromMiInfo(miInfoPath + "/date", deviceId);
                    deviceModel.BuildDateUtc = GetDecryptInfoFromMiInfo(miInfoPath + "/date_utc", deviceId);
                    deviceModel.BuildDisplayId = GetDecryptInfoFromMiInfo(miInfoPath + "/display_id", deviceId);
                    deviceModel.Fingerprint = GetDecryptInfoFromMiInfo(miInfoPath + "/fingerprint", deviceId);
                    deviceModel.BuildId = GetDecryptInfoFromMiInfo(miInfoPath + "/build_id", deviceId);
                    deviceModel.Release = GetDecryptInfoFromMiInfo(miInfoPath + "/release", deviceId);
                    deviceModel.SecurityPath = GetDecryptInfoFromMiInfo(miInfoPath + "/security_patch", deviceId);
                    deviceModel.BuildFlavor = GetDecryptInfoFromMiInfo(miInfoPath + "/build_flavor", deviceId);
                    deviceModel.BuildHost = GetDecryptInfoFromMiInfo(miInfoPath + "/build_host", deviceId);
                    deviceModel.SimPhoneNumber = GetDecryptInfoFromMiInfo(miInfoPath + "/phone_number", deviceId);
                    deviceModel.IMSI = GetDecryptInfoFromMiInfo(miInfoPath + "/imsi", deviceId);
                    deviceModel.ICCID = GetDecryptInfoFromMiInfo(miInfoPath + "/iccid", deviceId);
                    deviceModel.SimOperatorName = GetDecryptInfoFromMiInfo(miInfoPath + "/network_name", deviceId);
                    deviceModel.SimOperatorCountry = GetDecryptInfoFromMiInfo(miInfoPath + "/network_country", deviceId);
                    deviceModel.SimOperatorNumeric = GetDecryptInfoFromMiInfo(miInfoPath + "/network_numeric", deviceId);
                    deviceModel.Latitude = GetDecryptInfoFromMiInfo(miInfoPath + "/latitude", deviceId);
                    deviceModel.Longitude = GetDecryptInfoFromMiInfo(miInfoPath + "/longitude", deviceId);
                    deviceModel.Timezone = GetDecryptInfoFromMiInfo(miInfoPath + "/timezone", deviceId);

                    // Thông tin bổ sung mới
                    deviceModel.Name = GetDecryptInfoFromMiInfo(miInfoPath + "/device_name", deviceId);
                    deviceModel.RadioVersion = GetDecryptInfoFromMiInfo(miInfoPath + "/radio_version", deviceId);
                    deviceModel.Altitude = GetDecryptInfoFromMiInfo(miInfoPath + "/altitude", deviceId);
                    deviceModel.CountryCode = GetDecryptInfoFromMiInfo(miInfoPath + "/country_code", deviceId);
                    deviceModel.Language = GetDecryptInfoFromMiInfo(miInfoPath + "/language", deviceId);
                    deviceModel.LocaleLanguage = GetDecryptInfoFromMiInfo(miInfoPath + "/locale_language", deviceId);
                    deviceModel.LocaleCountry = GetDecryptInfoFromMiInfo(miInfoPath + "/locale_country", deviceId);
                    deviceModel.BlueToothMacAddress = GetDecryptInfoFromMiInfo(miInfoPath + "/bluetooth_mac_address", deviceId);
                    deviceModel.EID = GetDecryptInfoFromMiInfo(miInfoPath + "/eid", deviceId);
                    deviceModel.Gaid = GetDecryptInfoFromMiInfo(miInfoPath + "/gaid", deviceId);
                    deviceModel.Gsf = GetDecryptInfoFromMiInfo(miInfoPath + "/gsf", deviceId);
                    deviceModel.Gpu = GetDecryptInfoFromMiInfo(miInfoPath + "/gpu", deviceId);
                    deviceModel.Safety_net = GetDecryptInfoFromMiInfo(miInfoPath + "/safety_net", deviceId);
                    deviceModel.Tags = GetDecryptInfoFromMiInfo(miInfoPath + "/tags", deviceId);
                    deviceModel.GLVendor = GetDecryptInfoFromMiInfo(miInfoPath + "/gl_vendor", deviceId);
                    deviceModel.GLRenderer = GetDecryptInfoFromMiInfo(miInfoPath + "/gl_renderer", deviceId);
                    deviceModel.SDK = GetDecryptInfoFromMiInfo(miInfoPath + "/sdk", deviceId);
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
        private static void DeleteSecurityPatch(string deviceId)
        {
            string miInfoPath = FindMiInfoFolder(deviceId);
            if (!string.IsNullOrEmpty(miInfoPath) && IsPathExists(deviceId, miInfoPath))
            {
                string source = miInfoPath + "/security_patch";
                string source2 = miInfoPath + "/security_patch_test";
                RemoveFile(source, deviceId);
                RemoveFile(source2, deviceId);
            }
        }
        public static bool IsPathExists(string deviceId, string path)
        {
            string pathListing = RunDeviceCommand("shell ls " + path, deviceId);
            return !string.IsNullOrEmpty(pathListing) && !pathListing.Contains("No such file or directory");
        }
        public static void DisableWifi(bool forceDisabled, bool enbaledOnBooted, string deviceId)
        {
            if (forceDisabled)
            {
                RunDeviceCommandNoReturn("shell svc wifi disable", deviceId, 5000);
            }
            if (enbaledOnBooted)
            {
                RunDeviceCommandNoReturn("shell settings put global wifi_on 1", deviceId, 5000);
            }
            else
            {
                RunDeviceCommandNoReturn("shell settings put global wifi_on 0", deviceId, 5000);
            }
            Thread.Sleep(1000);
        }
        public static void SetWifiState(bool enable, string deviceId)
        {
            RunDeviceCommandNoReturn("shell svc wifi " + (enable ? "enable" : "disable"), deviceId, 5000);
            Thread.Sleep(1000);
        }
        public static string CheckWifiState(string deviceId)
        {
            string result = "enabled";
            if (RunDeviceCommand("shell \"dumpsys wifi | grep 'Wi-Fi is'\"", deviceId).Contains("Wi-Fi is disabled"))
            {
                result = "disabled";
            }
            return result;
        }
        public static bool IsDeviceConnected(string deviceId)
        {
            bool result;
            try
            {
                result = GetAllSerials().Any((DeviceModel x) => x.DeviceId.Equals(deviceId));
            }
            catch
            {
                result = false;
            }
            return result;
        }

        public static string FindMiInfoFolder(string deviceId)
        {
            bool hasSystemMiInfo = IsPathExists(deviceId, "/system/etc/mi_info");
            string result;
            if (hasSystemMiInfo)
            {
                result = "/system/etc/mi_info";
            }
            else
            {
                if (IsPathExists(deviceId, "/system/system/etc/mi_info"))
                {
                    result = "/system/system/etc/mi_info";
                }
                else
                {
                    if (IsPathExists(deviceId, "/system_root/system/etc/mi_info"))
                    {
                        result = "/system_root/system/etc/mi_info";
                    }
                    else
                    {
                        if (IsPathExists(deviceId, "/data/mi_info"))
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
        public static string GetProxyManual(string deviceId)
        {
            string result;
            try
            {
                string[] wifiLogLines = RunDeviceCommand("shell \"logcat -d | grep Wifi\"", deviceId).Split(new string[]
                {
                    "\n",
                    "\r\n"
                }, StringSplitOptions.RemoveEmptyEntries);
                List<string> proxySettingLines = new List<string>();
                string[] wifiLogLinesToInspect = wifiLogLines;
                foreach (string logLine in wifiLogLinesToInspect)
                {
                    if (logLine.Contains("Proxy settings:"))
                    {
                        proxySettingLines.Add(logLine);
                    }
                }
                if (proxySettingLines.Count != 0 && proxySettingLines.Last<string>().Contains("STATIC"))
                {
                    List<string> proxyDetailLines = new List<string>();
                    wifiLogLinesToInspect = wifiLogLines;
                    foreach (string proxyLogLine in wifiLogLinesToInspect)
                    {
                        if (proxyLogLine.Contains("HTTP proxy:"))
                        {
                            proxyDetailLines.Add(proxyLogLine);
                        }
                    }
                    if (string.IsNullOrEmpty(proxyDetailLines.Last<string>()))
                    {
                        result = string.Empty;
                    }
                    else
                    {
                        string latestProxyLine = proxyDetailLines.Last<string>();
                        int length = latestProxyLine.Length;
                        int proxyHostStartIndex = latestProxyLine.LastIndexOf("[");
                        string proxyHost = latestProxyLine.Substring(proxyHostStartIndex + 1, latestProxyLine.LastIndexOf("]") - proxyHostStartIndex - 1);
                        string proxyPort = latestProxyLine.Substring(latestProxyLine.LastIndexOf("]") + 1).Split(new char[]
                        {
                            ' ',
                            '\t'
                        }, StringSplitOptions.RemoveEmptyEntries)[0];
                        if (!string.IsNullOrEmpty(proxyHost) && !string.IsNullOrEmpty(proxyPort))
                        {
                            result = proxyHost + ":" + proxyPort;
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
        public static string GetWifiProxyManual(string deviceId)
        {
            try
            {
                string wifiProxyDump = RunDeviceCommand("shell \"dumpsys wifi | grep HttpProxy\"", deviceId).Replace("\r\n", string.Empty);
                if (!string.IsNullOrEmpty(wifiProxyDump) && wifiProxyDump.Contains("HttpProxy:"))
                {
                    Regex regex = new Regex("\\[(.)+\\]");
                    Regex regex2 = new Regex("\\d+");
                    int proxySectionIndex = wifiProxyDump.IndexOf("HttpProxy:");
                    if (proxySectionIndex >= 0)
                    {
                        string proxyHost = regex.Match(wifiProxyDump.Substring(proxySectionIndex + 10)).Value.Replace("[", string.Empty).Replace("]", string.Empty);
                        string value = regex2.Match(wifiProxyDump.Substring(wifiProxyDump.IndexOf(proxyHost) + proxyHost.Length + 1)).Value;
                        if (!string.IsNullOrEmpty(proxyHost) && !string.IsNullOrEmpty(value))
                        {
                            return string.Join(":", new string[]
                            {
                                proxyHost,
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
        public static string GetCurrentProxyConfig(string deviceId)
        {
            string proxyConfig = GetSetting("http_proxy", deviceId);
            if (string.IsNullOrEmpty(proxyConfig) || proxyConfig.Equals(":0"))
            {
                proxyConfig = GetWifiProxyManual(deviceId);
            }
            return proxyConfig;
        }
        public static ProxyResponseModel? GetDevicePublicIP(string deviceSerial, string proxy = "")
        {
            ProxyResponseModel? result;
            try
            {
                string[] publicIpEndpoints = new string[]
                {
                    "http://ifconfig.io/ip",
                    "https://api64.ipify.org",
                    "http://v4v6.ipv6-test.com/api/myip.php"
                };
                string proxyArgument = "";
                string publicIpAddress = "";
                int i = 0;
                if (!string.IsNullOrEmpty(proxy))
                {
                    proxyArgument = "--proxy http://" + proxy;
                }
                while (i < publicIpEndpoints.Length)
                {
                    if (!string.IsNullOrEmpty(publicIpAddress))
                    {
                        break;
                    }
                    try
                    {
                        string publicIpCandidate = RunDeviceCommand("shell curl -s -S " + proxyArgument + " " + publicIpEndpoints[i], deviceSerial).Replace("\r\n", string.Empty);
                        IPAddress? ipaddress;
                        if (IPAddress.TryParse(publicIpCandidate, out ipaddress))
                        {
                            publicIpAddress = publicIpCandidate;
                            break;
                        }
                    }
                    catch
                    {
                    }
                    i++;
                }
                if (!string.IsNullOrEmpty(publicIpAddress))
                {
                    using (WebConnection webConnection = new WebConnection())
                    {
                        webConnection.Timeout = 15;
                        return JsonService<ProxyResponseModel>.TextToJsonObject(webConnection.DownloadString("http://pro.ip-api.com/json/" + publicIpAddress + "?key=IwWimzV1FTxXk3v"));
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
        public static void OnOffScreen(string deviceId)
        {
            RunDeviceCommandNoReturn("shell input keyevent KEYCODE_POWER", deviceId, 5000);
        }
        public static int GetBatterLevel(string deviceId)
        {
            int result;
            try
            {
                int batteryLevel = 0;
                string batteryLevelOutput = RunDeviceCommand("shell \"dumpsys battery | grep level\"", deviceId);
                if (batteryLevelOutput.Contains("level:"))
                {
                    batteryLevel = Convert.ToInt32(batteryLevelOutput.Split(new char[]
                    {
                        ':'
                    })[1].Trim());
                }
                result = batteryLevel;
            }
            catch
            {
                result = 0;
            }
            return result;
        }
        public static void OpenPackage(string package, string deviceSerial)
        {
            RunDeviceCommandNoReturn("shell \"monkey -p " + package + " -c android.intent.category.LAUNCHER 1\"", deviceSerial, 5000);
        }
        public static void OpenClassName(string className, string deviceId)
        {
            RunDeviceCommandNoReturn("shell am start -a " + className, deviceId, 5000);
        }
        public static bool CheckUIDumpSuccess(string deviceIP)
        {
            return RunDeviceCommand("shell uiautomator dump -x", deviceIP).Contains("dumped to");
        }
        public static string ReadFromFile(string path, string deviceSerial)
        {
            return RunDeviceCommand("shell \"cat " + path + "\"", deviceSerial);
        }
        public static string Curl(string sites, string deviceId, string method = "", string header = "")
        {
            if (!string.IsNullOrEmpty(header))
            {
                header = "-H '" + header + "'";
            }
            if (!string.IsNullOrEmpty(method))
            {
                method = "-X " + method;
            }
            return RunDeviceCommand(string.Concat(new string[]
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
        public static void EnablePackage(string package, bool isEnabled, string deviceId)
        {
            if (isEnabled)
            {
                RunDeviceCommandNoReturn("shell pm enable " + package, deviceId, 5000);
            }
            else
            {
                RunDeviceCommandNoReturn("shell pm disable-user " + package, deviceId, 5000);
            }
        }
        public static void ResetSEContext(string path, string deviceId)
        {
            RunDeviceCommandNoReturn("shell restorecon -Rv " + path, deviceId, 5000);
        }
        public static void UpdateSettingsInTWRP(string deviceId, bool isOnWifi, string device_name, string android_id, int screenLock = 1)
        {
            CreateTempFolder(deviceId);
            string remoteGlobalSettingsPath = "/data/system/users/0/settings_global.xml";
            string localGlobalSettingsPath = AppStoragePathService.Default.GetDevicePath(deviceId, "settings_global.xml");
            try
            {
                PullOrPushFile(FileTransferAction.PULL, remoteGlobalSettingsPath, localGlobalSettingsPath, deviceId);
                XmlService.EditSettingsValue(localGlobalSettingsPath, "wifi_on", "value", isOnWifi ? "1" : "0");
                XmlService.EditSettingsValue(localGlobalSettingsPath, "wifi_on", "package", "android");
                if (!string.IsNullOrEmpty(device_name))
                {
                    XmlService.EditSettingsValue(localGlobalSettingsPath, "device_name", "value", device_name);
                    XmlService.EditSettingsValue(localGlobalSettingsPath, "device_name", "defaultValue", device_name);
                    XmlService.EditSettingsValue(localGlobalSettingsPath, "device_name", "package", "android");
                }
                PullOrPushFile(FileTransferAction.PUSH, localGlobalSettingsPath, remoteGlobalSettingsPath, deviceId);
                File.Delete(localGlobalSettingsPath);
            }
            catch
            {
            }
            string remoteSecureSettingsPath = "/data/system/users/0/settings_secure.xml";
            string localSecureSettingsPath = AppStoragePathService.Default.GetDevicePath(deviceId, "settings_secure.xml");
            try
            {
                PullOrPushFile(FileTransferAction.PULL, remoteSecureSettingsPath, localSecureSettingsPath, deviceId);
                if (!string.IsNullOrEmpty(android_id))
                {
                    XmlService.EditSettingsValue(localSecureSettingsPath, "android_id", "value", android_id);
                    XmlService.EditSettingsValue(localSecureSettingsPath, "android_id", "defaultValue", android_id);
                    XmlService.EditSettingsValue(localSecureSettingsPath, "android_id", "package", "android");
                }
                XmlService.EditSettingsValue(localSecureSettingsPath, "lockscreen.disabled", "value", screenLock.ToString());
                XmlService.EditSettingsValue(localSecureSettingsPath, "lockscreen.disabled", "defaultValue", screenLock.ToString());
                XmlService.EditSettingsValue(localSecureSettingsPath, "lockscreen.disabled", "package", "android");
                PullOrPushFile(FileTransferAction.PUSH, localSecureSettingsPath, remoteSecureSettingsPath, deviceId);
                File.Delete(localSecureSettingsPath);
            }
            catch
            {
            }
        }
        public static void AutoLoginGmailAction(DeviceModel device, string action)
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
                                            Tap(device.DeviceId, 500, 730);
                                            break;
                                        case PhoneType.SamsungS7:
                                            Tap(device.DeviceId, 500, 850);
                                            break;
                                        case PhoneType.SamsungS9:
                                            Tap(device.DeviceId, 500, 880);
                                            break;
                                        case PhoneType.Pixel3a:
                                            Tap(device.DeviceId, 500, 735);
                                            break;
                                        case PhoneType.Pixel3aXL:
                                            Tap(device.DeviceId, 500, 610);
                                            break;
                                    }
                                }
                            }
                            else
                            {
                                switch (device.PhoneType)
                                {
                                    case PhoneType.XiaoMiA1:
                                        Tap(device.DeviceId, 865, 1765);
                                        break;
                                    case PhoneType.SamsungS7:
                                        Tap(device.DeviceId, 1200, 2400);
                                        break;
                                    case PhoneType.SamsungS9:
                                        Tap(device.DeviceId, 1160, 2100);
                                        Tap(device.DeviceId, 1160, 1800);
                                        break;
                                    case PhoneType.Pixel3a:
                                        Tap(device.DeviceId, 850, 1650);
                                        Tap(device.DeviceId, 850, 1430);
                                        break;
                                    case PhoneType.Pixel3aXL:
                                        Tap(device.DeviceId, 910, 1450);
                                        Tap(device.DeviceId, 910, 1250);
                                        break;
                                }
                            }
                        }
                        else
                        {
                            switch (device.PhoneType)
                            {
                                case PhoneType.XiaoMiA1:
                                    Tap(device.DeviceId, 880, 1810);
                                    break;
                                case PhoneType.SamsungS7:
                                    Tap(device.DeviceId, 1200, 2440);
                                    break;
                                case PhoneType.SamsungS9:
                                    Tap(device.DeviceId, 1200, 2665);
                                    break;
                                case PhoneType.Pixel3a:
                                    Tap(device.DeviceId, 850, 1985);
                                    break;
                                case PhoneType.Pixel3aXL:
                                    Tap(device.DeviceId, 930, 1950);
                                    break;
                            }
                        }
                    }
                    else
                    {
                        switch (device.PhoneType)
                        {
                            case PhoneType.XiaoMiA1:
                                Tap(device.DeviceId, 200, 1785);
                                break;
                            case PhoneType.SamsungS7:
                                Tap(device.DeviceId, 270, 2385);
                                Tap(device.DeviceId, 270, 2400);
                                Tap(device.DeviceId, 270, 2420);
                                break;
                            case PhoneType.SamsungS9:
                                Tap(device.DeviceId, 270, 2670);
                                Tap(device.DeviceId, 270, 2665);
                                Tap(device.DeviceId, 270, 2660);
                                break;
                            case PhoneType.Pixel3a:
                                Tap(device.DeviceId, 0, 0);
                                break;
                            case PhoneType.Pixel3aXL:
                                Tap(device.DeviceId, 0, 0);
                                break;
                        }
                    }
                }
                else
                {
                    switch (device.PhoneType)
                    {
                        case PhoneType.XiaoMiA1:
                            Tap(device.DeviceId, 120, 1800);
                            break;
                        case PhoneType.SamsungS7:
                            Tap(device.DeviceId, 150, 2420);
                            Tap(device.DeviceId, 150, 2410);
                            break;
                        case PhoneType.SamsungS9:
                            Tap(device.DeviceId, 150, 2650);
                            break;
                        case PhoneType.Pixel3a:
                            Tap(device.DeviceId, 0, 0);
                            break;
                        case PhoneType.Pixel3aXL:
                            Tap(device.DeviceId, 0, 0);
                            break;
                    }
                }
            }
            else
            {
                switch (device.PhoneType)
                {
                    case PhoneType.SamsungS9:
                        Tap(device.DeviceId, 500, 880);
                        break;
                    case PhoneType.Pixel3a:
                        Tap(device.DeviceId, 0, 0);
                        break;
                    case PhoneType.Pixel3aXL:
                        Tap(device.DeviceId, 0, 0);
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

            return RunDeviceCommand("shell " + command, deviceId);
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

            RunDeviceCommandNoReturn("shell " + command, deviceId, timeout);
        }

        public static void StartApp(string deviceId, string packageName, string? activityName = null)
        {
            if (string.IsNullOrWhiteSpace(packageName))
            {
                throw new Exception("Thiếu packageName");
            }

            if (!string.IsNullOrWhiteSpace(activityName))
            {
                RunDeviceCommandNoReturn(
                    $"shell am start -n {packageName}/{activityName}",
                    deviceId,
                    5000
                );

                return;
            }

            RunDeviceCommandNoReturn(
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

            RunDeviceCommandNoReturn($"shell am force-stop {packageName}", deviceId, 5000);
        }

        public static void Tap(string deviceId, int x, int y)
        {
            RunDeviceCommandNoReturn($"shell input tap {x} {y}", deviceId, 5000);
        }

        public static void Swipe(string deviceId, int x1, int y1, int x2, int y2, int duration = 400)
        {
            if (duration <= 0)
            {
                duration = 400;
            }

            RunDeviceCommandNoReturn(
                $"shell input swipe {x1} {y1} {x2} {y2} {duration}",
                deviceId,
                5000
            );
        }

        public static void PressKey(string deviceId, int keyCode)
        {
            RunDeviceCommandNoReturn($"shell input keyevent {keyCode}", deviceId, 5000);
        }

        public static void PressKey(string deviceId, string keyCode)
        {
            string normalizedKeyCode = keyCode.Trim().ToUpperInvariant();
            if (
                string.IsNullOrWhiteSpace(normalizedKeyCode) ||
                !Regex.IsMatch(normalizedKeyCode, "^[A-Z0-9_]+$")
            )
            {
                throw new ArgumentException($"Key code không hợp lệ: {keyCode}");
            }

            RunDeviceCommandNoReturn($"shell input keyevent {normalizedKeyCode}", deviceId, 5000);
        }

        public static void Roll(string deviceId, int dx, int dy)
        {
            RunDeviceCommandNoReturn($"shell input roll {dx} {dy}", deviceId, 5000);
        }

        public static void Press(string deviceId)
        {
            RunDeviceCommandNoReturn("shell input press", deviceId, 5000);
        }

        public static void PressTrackball(string deviceId)
        {
            RunDeviceCommandNoReturn("shell input trackball press", deviceId, 5000);
        }

        public static void TypeText(string deviceId, string inputText, int delay = 0)
        {
            if (string.IsNullOrEmpty(inputText))
            {
                return;
            }

            if (inputText.Any(character => character > 127))
            {
                TypeUnicodeText(deviceId, inputText, delay);
                return;
            }

            if (delay > 0)
            {
                TextElementEnumerator textElements =
                    StringInfo.GetTextElementEnumerator(inputText);
                while (textElements.MoveNext())
                {
                    TypeAsciiText(deviceId, textElements.GetTextElement());
                    Thread.Sleep(delay);
                }
                return;
            }

            TypeAsciiText(deviceId, inputText);
        }

        public static void TypeUnicodeText(string deviceId, string inputText, int delay = 0)
        {
            if (string.IsNullOrEmpty(inputText))
            {
                return;
            }

            string adbKeyboardPackage =
                RunDeviceCommand("shell pm path com.android.adbkeyboard", deviceId).Trim();
            if (!adbKeyboardPackage.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception(
                    $"Thiết bị {deviceId} chưa cài ADBKeyboard ({AdbKeyboardInputMethod})"
                );
            }

            string previousInputMethod =
                RunDeviceCommand("shell settings get secure default_input_method", deviceId).Trim();

            try
            {
                RunDeviceCommand("shell ime enable " + AdbKeyboardInputMethod, deviceId);
                RunDeviceCommand("shell ime set " + AdbKeyboardInputMethod, deviceId);
                Thread.Sleep(100);

                if (delay <= 0)
                {
                    SendUnicodeText(deviceId, inputText);
                    return;
                }

                TextElementEnumerator textElements =
                    StringInfo.GetTextElementEnumerator(inputText);
                while (textElements.MoveNext())
                {
                    SendUnicodeText(deviceId, textElements.GetTextElement());
                    Thread.Sleep(delay);
                }
            }
            finally
            {
                if (
                    !string.IsNullOrWhiteSpace(previousInputMethod) &&
                    !string.Equals(previousInputMethod, "null", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(previousInputMethod, AdbKeyboardInputMethod, StringComparison.Ordinal)
                )
                {
                    RunDeviceCommand("shell ime set " + previousInputMethod, deviceId);
                }
            }
        }

        private static void TypeAsciiText(string deviceId, string inputText)
        {
            var safeText = EscapeInputText(inputText);

            RunDeviceCommandNoReturn($"shell input text \"{safeText}\"", deviceId, 5000);
        }

        private static void SendUnicodeText(string deviceId, string inputText)
        {
            string base64Text = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(inputText)
            );

            RunDeviceCommand(
                $"shell am broadcast -a ADB_INPUT_B64 --es msg {base64Text}",
                deviceId
            );
        }

        private static string EscapeInputText(string inputText)
        {
            return inputText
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
