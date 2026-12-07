using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Enums
{
    public class Constants
    {
        public class Package_Data
        {
            public static readonly string ROOT_PATH = "/";
            public static readonly string APPSDATA_PATH = "/data/local/tmp/AppsData/";
            public static readonly string RRS_PATH = "/data/local/tmp/RRS/";
            public static readonly string APPSDATA_DESCRIPTION_FILE = "/appdatainfo.json";
            public static readonly string DEFAULT_DATA_PATH = "/data/data/";
            public static readonly string SDCARD_PATH = "/sdcard/";
            public static readonly string SDCARD_ALLFILES_PATH = "~/mnt/sdcard/*";
            public static readonly string KEYSTORE_FILES_PATH = "~/data/misc/keystore/user_0/*";
            public static readonly string KEYSTORE_PATH = "~/data/misc/keystore/";
            public static readonly string GMS = "~/data/data/com.google.android.gms/*";
            public static readonly string GSF = "~/data/data/com.google.android.gsf/*";
            public static readonly string VENDING = "~/data/data/com.android.vending/*";
            public static readonly string CHROME = "~/data/data/com.android.chrome/*";
            public static readonly string SYSTEM_SYNC = "~/data/system/sync/*";
            public static readonly string SYSTEM_CE = "~/data/system_ce/0/*";
            public static readonly string SYSTEM_DE = "~/data/system_de/0/*";
            public static readonly string JELLY = "~/data/data/org.lineageos.jelly/*";
            public static readonly string IMS = "~/data/data/com.google.android.ims/*";
            public static readonly string GMAIL = "~/data/data/com.google.android.gm/*";
            public static readonly string PLAY_GAME = "~/data/data/com.google.android.play.games/*";
            public static readonly string HTML_VIEWER = "~/data/data/com.android.htmlviewer/*";
            public static readonly string WEBVIEW = "~/data/data/com.android.webview/*";
            public static readonly string GOOGLE_BACKUPTRANSPORT = "~/data/data/com.google.android.backuptransport/*";
            public static readonly string LOCATION = "~/data/data/com.android.location.fused/*";
            public static readonly string YOUTUBE = "~/data/data/com.google.android.youtube/*";
            public static readonly string APPS = "~/data/data/com.google.android.apps.docs/*";
            public static readonly string GAID = "~/data/data/com.google.android.gms/shared_prefs/adid_settings.xml";
        }
        public class GlobalAndroidSettings
        {
            public static readonly string MI_PREFIX = "mi_";
            public static readonly string IMEI0 = Constants.GlobalAndroidSettings.MI_PREFIX + "imei_number";
            public static readonly string IMEI1 = Constants.GlobalAndroidSettings.MI_PREFIX + "imei_number1";
            public static readonly string ICCID = Constants.GlobalAndroidSettings.MI_PREFIX + "iccid";
            public static readonly string IMSI = Constants.GlobalAndroidSettings.MI_PREFIX + "imsi";
            public static readonly string SIM_OPERATOR_COUNTRY = Constants.GlobalAndroidSettings.MI_PREFIX + "sim_operator_country";
            public static readonly string SIM_OPERATOR_NUMERIC = Constants.GlobalAndroidSettings.MI_PREFIX + "sim_operator_numeric";
            public static readonly string SIM_OPERATOR_NAME = Constants.GlobalAndroidSettings.MI_PREFIX + "sim_operator_name";
            public static readonly string HARDWARE_SERIALNO = Constants.GlobalAndroidSettings.MI_PREFIX + "hardware_serialno";
            public static readonly string LONGITUDE = Constants.GlobalAndroidSettings.MI_PREFIX + "longitude";
            public static readonly string LATITUDE = Constants.GlobalAndroidSettings.MI_PREFIX + "latitude";
            public static readonly string NETWORK_OPERATOR_COUNTRY = Constants.GlobalAndroidSettings.MI_PREFIX + "network_operator_country";
            public static readonly string NETWORK_OPERATOR_NUMERIC = Constants.GlobalAndroidSettings.MI_PREFIX + "network_operator_numeric";
            public static readonly string NETWORK_OPERATOR_NAME = Constants.GlobalAndroidSettings.MI_PREFIX + "network_operator_name";
            public static readonly string SIM_PHONE_NUMBER = Constants.GlobalAndroidSettings.MI_PREFIX + "line1_number";
            public static readonly string ANDROID_ID = Constants.GlobalAndroidSettings.MI_PREFIX + "android_id";
        }
        public class BackUpFolderList
        {
            public static string GetListBackUpFolderAndroid9()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid9);
            }
            public static string GetListBackUpFolderAndroid10()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid10);
            }
            public static string GetListBackUpFolderAndroid11()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid11);
            }
            public static string GetListBackUpFolderAndroid12()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid12);
            }
            public static string GetListExcludeFolderExtractAndroid9()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid9);
            }
            public static string GetListExcludeFolderExtractAndroid10()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid10);
            }
            public static string GetListExcludeFolderExtractAndroid11()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid11);
            }
            public static string GetListExcludeFolderExtractAndroid12()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid12);
            }
            private static readonly object excludeFolderExtractAndroid9 = new string[]
            {
                "--exclude \"data/system/package-cstats.list\"",
                "--exclude \"data/system/package-dcl.list\"",
                "--exclude \"data/system/package-dex-usage.list\"",
                "--exclude \"data/system/package-usage.list\"",
                "--exclude \"data/system/package-watchdog.xml\"",
                "--exclude \"data/system/package_cache\"",
                "--exclude \"data/system/packages-warnings.xml\"",
                "--exclude \"data/system/users/0.xml\"",
                "--exclude \"data/system/users/userlist.xml\"",
                "--exclude \"data/system/packages.list\"",
                "--exclude \"data/system/packages.xml\"",
                "--exclude \"data/system/recoverablekeystore\""
            };
            private static readonly object excludeFolderExtractAndroid10 = new string[]
            {
                "--exclude \"data/system/package-cstats.list\"",
                "--exclude \"data/system/package-dcl.list\"",
                "--exclude \"data/system/package-dex-usage.list\"",
                "--exclude \"data/system/package-usage.list\"",
                "--exclude \"data/system/package-watchdog.xml\"",
                "--exclude \"data/system/package_cache\"",
                "--exclude \"data/system/packages-warnings.xml\"",
                "--exclude \"data/system/users/0.xml\"",
                "--exclude \"data/system/users/userlist.xml\"",
                "--exclude \"data/system/packages.list\"",
                "--exclude \"data/system/packages.xml\"",
                "--exclude \"data/system/recoverablekeystore\""
            };
            private static readonly object excludeFolderExtractAndroid11 = new string[]
            {
                "--exclude \"data/system/package-cstats.list\"",
                "--exclude \"data/system/package-dcl.list\"",
                "--exclude \"data/system/package-dex-usage.list\"",
                "--exclude \"data/system/package-usage.list\"",
                "--exclude \"data/system/package-watchdog.xml\"",
                "--exclude \"data/system/package_cache\"",
                "--exclude \"data/system/packages-warnings.xml\"",
                "--exclude \"data/system/users/0.xml\"",
                "--exclude \"data/system/users/userlist.xml\"",
                "--exclude \"data/system/users/0/wallpaper_info*\"",
                "--exclude \"data/system/users/0/package-restrictions.xml\"",
                "--exclude \"data/system/packages.list\"",
                "--exclude \"data/system/packages.xml\"",
                "--exclude \"data/system/recoverablekeystore\""
            };
            private static readonly object excludeFolderExtractAndroid12 = new string[]
            {
                "--exclude \"data/app\"",
                "--exclude \"data/system/package-cstats.list\"",
                "--exclude \"data/system/package-dcl.list\"",
                "--exclude \"data/system/package-dex-usage.list\"",
                "--exclude \"data/system/package-usage.list\"",
                "--exclude \"data/system/package-watchdog.xml\"",
                "--exclude \"data/system/package_cache\"",
                "--exclude \"data/system/packages-warnings.xml\"",
                "--exclude \"data/system/users/0.xml\"",
                "--exclude \"data/system/users/userlist.xml\"",
                "--exclude \"data/system/packages.list\"",
                "--exclude \"data/system/packages.xml\"",
                "--exclude \"data/system/recoverablekeystore\""
            };
            private static readonly object backUpSystemFolderListAndroid9 = new string[]
            {
                " /data/system ",
                " /data/system_de ",
                " /data/system_ce ",
                " /system/system/etc/mi_info",
                " /system/etc/mi_info",
                " /data/data/com.android.vending ",
                " /data/data/com.google.android.gms ",
                " /data/data/com.google.android.gsf ",
                " /data/data/com.google.android.gsf.login ",
                " /data/data/com.google.android.gm ",
                " /data/user_de/0/com.android.vending ",
                " /data/user_de/0/com.google.android.gms ",
                " /data/user_de/0/com.google.android.gsf ",
                " /data/user_de/0/com.google.android.gsf.login ",
                " /data/user_de/0/com.google.android.gm ",
                " /sdcard/Android/data/com.android.vending ",
                " /sdcard/Android/data/com.google.android.gms ",
                " /sdcard/Android/data/com.google.android.gsf ",
                " /sdcard/Android/data/com.google.android.gsf.login ",
                " /sdcard/Android/data/com.google.android.gm ",
                " /data/misc/profiles/cur/0/com.android.vending ",
                " /data/misc/profiles/cur/0/com.google.android.gms ",
                " /data/misc/profiles/cur/0/com.google.android.gsf ",
                " /data/misc/profiles/cur/0/com.google.android.gsf.login ",
                " /data/misc/profiles/cur/0/com.google.android.gm ",
                " /data/misc/profiles/ref/0/com.android.vending ",
                " /data/misc/profiles/ref/0/com.google.android.gms ",
                " /data/misc/profiles/ref/0/com.google.android.gsf ",
                " /data/misc/profiles/ref/0/com.google.android.gsf.login ",
                " /data/misc/profiles/ref/0/com.google.android.gm "
            };
            private static readonly object backUpSystemFolderListAndroid10 = new string[]
            {
                " /data/system ",
                " /data/system_de ",
                " /data/system_ce ",
                " /system/etc/mi_info",
                " /data/data/com.android.vending ",
                " /data/data/com.google.android.gms ",
                " /data/data/com.google.android.gsf ",
                " /data/data/com.google.android.gsf.login ",
                " /data/data/com.google.android.gm ",
                " /data/user_de/0/com.android.vending ",
                " /data/user_de/0/com.google.android.gms ",
                " /data/user_de/0/com.google.android.gsf ",
                " /data/user_de/0/com.google.android.gsf.login ",
                " /data/user_de/0/com.google.android.gm ",
                " /sdcard/Android/data/com.android.vending ",
                " /sdcard/Android/data/com.google.android.gms ",
                " /sdcard/Android/data/com.google.android.gsf ",
                " /sdcard/Android/data/com.google.android.gsf.login ",
                " /sdcard/Android/data/com.google.android.gm ",
                " /data/misc/profiles/cur/0/com.android.vending ",
                " /data/misc/profiles/cur/0/com.google.android.gms ",
                " /data/misc/profiles/cur/0/com.google.android.gsf ",
                " /data/misc/profiles/cur/0/com.google.android.gsf.login ",
                " /data/misc/profiles/cur/0/com.google.android.gm ",
                " /data/misc/profiles/ref/0/com.android.vending ",
                " /data/misc/profiles/ref/0/com.google.android.gms ",
                " /data/misc/profiles/ref/0/com.google.android.gsf ",
                " /data/misc/profiles/ref/0/com.google.android.gsf.login ",
                " /data/misc/profiles/ref/0/com.google.android.gm "
            };
            private static readonly object backUpSystemFolderListAndroid11 = new string[]
            {
                " /data/system ",
                " /data/system_de ",
                " /data/system_ce ",
                " /system_root/system/etc/mi_info",
                " /data/data/com.android.vending ",
                " /data/data/com.google.android.gms ",
                " /data/data/com.google.android.gsf ",
                " /data/data/com.google.android.gsf.login ",
                " /data/data/com.google.android.gm ",
                " /data/user_de/0/com.android.vending ",
                " /data/user_de/0/com.google.android.gms ",
                " /data/user_de/0/com.google.android.gsf ",
                " /data/user_de/0/com.google.android.gsf.login ",
                " /data/user_de/0/com.google.android.gm ",
                " /data/user/0/com.android.vending ",
                " /data/user/0/com.google.android.gms ",
                " /data/user/0/com.google.android.gsf ",
                " /data/user/0/com.google.android.gsf.login ",
                " /data/user/0/com.google.android.gm ",
                " /sdcard/Android/data/com.android.vending ",
                " /sdcard/Android/data/com.google.android.gms ",
                " /sdcard/Android/data/com.google.android.gsf ",
                " /sdcard/Android/data/com.google.android.gsf.login ",
                " /sdcard/Android/data/com.google.android.gm ",
                " /data/misc/profiles/cur/0/com.android.vending ",
                " /data/misc/profiles/cur/0/com.google.android.gms ",
                " /data/misc/profiles/cur/0/com.google.android.gsf ",
                " /data/misc/profiles/cur/0/com.google.android.gsf.login ",
                " /data/misc/profiles/cur/0/com.google.android.gm ",
                " /data/misc/profiles/ref/0/com.android.vending ",
                " /data/misc/profiles/ref/0/com.google.android.gms ",
                " /data/misc/profiles/ref/0/com.google.android.gsf ",
                " /data/misc/profiles/ref/0/com.google.android.gsf.login ",
                " /data/misc/profiles/ref/0/com.google.android.gm ",
                " /data/misc/profiles/ref/com.android.vending ",
                " /data/misc/profiles/ref/com.google.android.gms ",
                " /data/misc/profiles/ref/com.google.android.gsf ",
                " /data/misc/profiles/ref/com.google.android.gsf.login ",
                " /data/misc/profiles/ref/com.google.android.gm "
            };
            private static readonly object backUpSystemFolderListAndroid12 = new string[]
            {
                " /data/system ",
                " /data/system_de ",
                " /data/system_ce ",
                " /system/etc/mi_info",
                " /data/data/com.android.vending ",
                " /data/data/com.google.android.gms ",
                " /data/data/com.google.android.gsf ",
                " /data/data/com.google.android.gsf.login ",
                " /data/data/com.google.android.gm ",
                " /data/user_de/0/com.android.vending ",
                " /data/user_de/0/com.google.android.gms ",
                " /data/user_de/0/com.google.android.gsf ",
                " /data/user_de/0/com.google.android.gsf.login ",
                " /data/user_de/0/com.google.android.gm ",
                " /sdcard/Android/data/com.android.vending ",
                " /sdcard/Android/data/com.google.android.gms ",
                " /sdcard/Android/data/com.google.android.gsf ",
                " /sdcard/Android/data/com.google.android.gsf.login ",
                " /sdcard/Android/data/com.google.android.gm ",
                " /data/misc/profiles/cur/0/com.android.vending ",
                " /data/misc/profiles/cur/0/com.google.android.gms ",
                " /data/misc/profiles/cur/0/com.google.android.gsf ",
                " /data/misc/profiles/cur/0/com.google.android.gsf.login ",
                " /data/misc/profiles/cur/0/com.google.android.gm ",
                " /data/misc/profiles/ref/com.android.vending ",
                " /data/misc/profiles/ref/com.google.android.gms ",
                " /data/misc/profiles/ref/com.google.android.gsf ",
                " /data/misc/profiles/ref/com.google.android.gsf.login ",
                " /data/misc/profiles/ref/com.google.android.gm ",
                " /data/media/0/Android/data/com.android.vending ",
                " /data/media/0/Android/data/com.google.android.gms ",
                " /data/media/0/Android/data/com.google.android.gsf ",
                " /data/media/0/Android/data/com.google.android.gsf.login ",
                " /data/media/0/Android/data/com.google.android.gm "
            };
        }
        public class PackageName
        {
            public static readonly string ADB_CHANGE_LANGUAGE = "net.sanapeli.adbchangelanguage";
            public static readonly string GMS = "com.google.android.gms";
            public static readonly string GSF = "com.google.android.gsf";
            public static readonly string IMS = "com.google.android.ims";
            public static readonly string VENDING = "com.android.vending";
            public static readonly string PLAY_GAMES = "com.google.android.play.games";
            public static readonly string PROVIDER_DOWNLOAD = "com.android.providers.downloads";
            public static readonly string PROVIDER_DOWNLOAD_UI = "com.android.providers.downloads.ui";
        }
        public enum KeyEventCode
        {
            KEYCODE_APP_SWITCH = 187,
            HOME = 3,
            BACK,
            KEYCODE_ENTER = 66,
            KEYCODE_TAB = 61
        }
        public class URL_CHECK_PROXY
        {
            public const string URL_CHECK_IP = "http://pro.ip-api.com/json/?key=IwWimzV1FTxXk3v";
            public const string URL_CHECK_BY_IP = "http://pro.ip-api.com/json/{0}?key=IwWimzV1FTxXk3v";
            public const string URL_CHECK_IPv4v6 = "http://v4v6.ipv6-test.com/api/myip.php";
            public const string URL_CHECK_IPv4v6_IFCONFIG = "http://ifconfig.io/ip";
            public const string URL_CHECK_IPv4v6_API64 = "https://api64.ipify.org";
        }
    }
}
