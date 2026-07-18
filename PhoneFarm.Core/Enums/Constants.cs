using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Enums
{
    public class Constants
    {
        // Token: 0x02000075 RID: 117
        public class Package_Data
        {
            // Token: 0x040003E5 RID: 997
            public static readonly string ROOT_PATH = "/";

            // Token: 0x040003E6 RID: 998
            public static readonly string APPSDATA_PATH = "/data/local/tmp/AppsData/";

            // Token: 0x040003E7 RID: 999
            public static readonly string RRS_PATH = "/data/local/tmp/RRS/";

            // Token: 0x040003E8 RID: 1000
            public static readonly string APPSDATA_DESCRIPTION_FILE = "/appdatainfo.json";

            // Token: 0x040003E9 RID: 1001
            public static readonly string DEFAULT_DATA_PATH = "/data/data/";

            // Token: 0x040003EA RID: 1002
            public static readonly string SDCARD_PATH = "/sdcard/";

            // Token: 0x040003EB RID: 1003
            public static readonly string SDCARD_ALLFILES_PATH = "~/mnt/sdcard/*";

            // Token: 0x040003EC RID: 1004
            public static readonly string KEYSTORE_FILES_PATH = "~/data/misc/keystore/user_0/*";

            // Token: 0x040003ED RID: 1005
            public static readonly string KEYSTORE_PATH = "~/data/misc/keystore/";

            // Token: 0x040003EE RID: 1006
            public static readonly string GMS = "~/data/data/com.google.android.gms/*";

            // Token: 0x040003EF RID: 1007
            public static readonly string GSF = "~/data/data/com.google.android.gsf/*";

            // Token: 0x040003F0 RID: 1008
            public static readonly string VENDING = "~/data/data/com.android.vending/*";

            // Token: 0x040003F1 RID: 1009
            public static readonly string CHROME = "~/data/data/com.android.chrome/*";

            // Token: 0x040003F2 RID: 1010
            public static readonly string SYSTEM_SYNC = "~/data/system/sync/*";

            // Token: 0x040003F3 RID: 1011
            public static readonly string SYSTEM_CE = "~/data/system_ce/0/*";

            // Token: 0x040003F4 RID: 1012
            public static readonly string SYSTEM_DE = "~/data/system_de/0/*";

            // Token: 0x040003F5 RID: 1013
            public static readonly string JELLY = "~/data/data/org.lineageos.jelly/*";

            // Token: 0x040003F6 RID: 1014
            public static readonly string IMS = "~/data/data/com.google.android.ims/*";

            // Token: 0x040003F7 RID: 1015
            public static readonly string GMAIL = "~/data/data/com.google.android.gm/*";

            // Token: 0x040003F8 RID: 1016
            public static readonly string PLAY_GAME = "~/data/data/com.google.android.play.games/*";

            // Token: 0x040003F9 RID: 1017
            public static readonly string HTML_VIEWER = "~/data/data/com.android.htmlviewer/*";

            // Token: 0x040003FA RID: 1018
            public static readonly string WEBVIEW = "~/data/data/com.android.webview/*";

            // Token: 0x040003FB RID: 1019
            public static readonly string GOOGLE_BACKUPTRANSPORT = "~/data/data/com.google.android.backuptransport/*";

            // Token: 0x040003FC RID: 1020
            public static readonly string LOCATION = "~/data/data/com.android.location.fused/*";

            // Token: 0x040003FD RID: 1021
            public static readonly string YOUTUBE = "~/data/data/com.google.android.youtube/*";

            // Token: 0x040003FE RID: 1022
            public static readonly string APPS = "~/data/data/com.google.android.apps.docs/*";

            // Token: 0x040003FF RID: 1023
            public static readonly string GAID = "~/data/data/com.google.android.gms/shared_prefs/adid_settings.xml";
        }

        // Token: 0x02000076 RID: 118
        public class GlobalAndroidSettings
        {
            // Token: 0x04000400 RID: 1024
            public static readonly string MI_PREFIX = "mi_";

            // Token: 0x04000401 RID: 1025
            public static readonly string IMEI0 = Constants.GlobalAndroidSettings.MI_PREFIX + "imei_number";

            // Token: 0x04000402 RID: 1026
            public static readonly string IMEI1 = Constants.GlobalAndroidSettings.MI_PREFIX + "imei_number1";

            // Token: 0x04000403 RID: 1027
            public static readonly string ICCID = Constants.GlobalAndroidSettings.MI_PREFIX + "iccid";

            // Token: 0x04000404 RID: 1028
            public static readonly string IMSI = Constants.GlobalAndroidSettings.MI_PREFIX + "imsi";

            // Token: 0x04000405 RID: 1029
            public static readonly string SIM_OPERATOR_COUNTRY = Constants.GlobalAndroidSettings.MI_PREFIX + "sim_operator_country";

            // Token: 0x04000406 RID: 1030
            public static readonly string SIM_OPERATOR_NUMERIC = Constants.GlobalAndroidSettings.MI_PREFIX + "sim_operator_numeric";

            // Token: 0x04000407 RID: 1031
            public static readonly string SIM_OPERATOR_NAME = Constants.GlobalAndroidSettings.MI_PREFIX + "sim_operator_name";

            // Token: 0x04000408 RID: 1032
            public static readonly string HARDWARE_SERIALNO = Constants.GlobalAndroidSettings.MI_PREFIX + "hardware_serialno";

            // Token: 0x04000409 RID: 1033
            public static readonly string LONGITUDE = Constants.GlobalAndroidSettings.MI_PREFIX + "longitude";

            // Token: 0x0400040A RID: 1034
            public static readonly string LATITUDE = Constants.GlobalAndroidSettings.MI_PREFIX + "latitude";

            // Token: 0x0400040B RID: 1035
            public static readonly string NETWORK_OPERATOR_COUNTRY = Constants.GlobalAndroidSettings.MI_PREFIX + "network_operator_country";

            // Token: 0x0400040C RID: 1036
            public static readonly string NETWORK_OPERATOR_NUMERIC = Constants.GlobalAndroidSettings.MI_PREFIX + "network_operator_numeric";

            // Token: 0x0400040D RID: 1037
            public static readonly string NETWORK_OPERATOR_NAME = Constants.GlobalAndroidSettings.MI_PREFIX + "network_operator_name";

            // Token: 0x0400040E RID: 1038
            public static readonly string SIM_PHONE_NUMBER = Constants.GlobalAndroidSettings.MI_PREFIX + "line1_number";

            // Token: 0x0400040F RID: 1039
            public static readonly string ANDROID_ID = Constants.GlobalAndroidSettings.MI_PREFIX + "android_id";
        }

        // Token: 0x02000077 RID: 119
        public class BackUpFolderList
        {
            // Token: 0x06000549 RID: 1353 RVA: 0x0003938C File Offset: 0x0003758C
            public static string GetListBackUpFolderAndroid9()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid9);
            }

            // Token: 0x0600054A RID: 1354 RVA: 0x000393B4 File Offset: 0x000375B4
            public static string GetListBackUpFolderAndroid10()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid10);
            }

            // Token: 0x0600054B RID: 1355 RVA: 0x000393DC File Offset: 0x000375DC
            public static string GetListBackUpFolderAndroid11()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid11);
            }

            // Token: 0x0600054C RID: 1356 RVA: 0x00039404 File Offset: 0x00037604
            public static string GetListBackUpFolderAndroid12()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.backUpSystemFolderListAndroid12);
            }

            // Token: 0x0600054D RID: 1357 RVA: 0x0003942C File Offset: 0x0003762C
            public static string GetListExcludeFolderExtractAndroid9()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid9);
            }

            // Token: 0x0600054E RID: 1358 RVA: 0x00039454 File Offset: 0x00037654
            public static string GetListExcludeFolderExtractAndroid10()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid10);
            }

            // Token: 0x0600054F RID: 1359 RVA: 0x0003947C File Offset: 0x0003767C
            public static string GetListExcludeFolderExtractAndroid11()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid11);
            }

            // Token: 0x06000550 RID: 1360 RVA: 0x000394A4 File Offset: 0x000376A4
            public static string GetListExcludeFolderExtractAndroid12()
            {
                return string.Join(" ", (string[])Constants.BackUpFolderList.excludeFolderExtractAndroid12);
            }

            // Token: 0x04000410 RID: 1040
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

            // Token: 0x04000411 RID: 1041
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

            // Token: 0x04000412 RID: 1042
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

            // Token: 0x04000413 RID: 1043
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

            // Token: 0x04000414 RID: 1044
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

            // Token: 0x04000415 RID: 1045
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

            // Token: 0x04000416 RID: 1046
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

            // Token: 0x04000417 RID: 1047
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

        // Token: 0x02000078 RID: 120
        public class PackageName
        {
            // Token: 0x04000418 RID: 1048
            public static readonly string ADB_CHANGE_LANGUAGE = "net.sanapeli.adbchangelanguage";

            // Token: 0x04000419 RID: 1049
            public static readonly string GMS = "com.google.android.gms";

            // Token: 0x0400041A RID: 1050
            public static readonly string GSF = "com.google.android.gsf";

            // Token: 0x0400041B RID: 1051
            public static readonly string IMS = "com.google.android.ims";

            // Token: 0x0400041C RID: 1052
            public static readonly string VENDING = "com.android.vending";

            // Token: 0x0400041D RID: 1053
            public static readonly string PLAY_GAMES = "com.google.android.play.games";

            // Token: 0x0400041E RID: 1054
            public static readonly string PROVIDER_DOWNLOAD = "com.android.providers.downloads";

            // Token: 0x0400041F RID: 1055
            public static readonly string PROVIDER_DOWNLOAD_UI = "com.android.providers.downloads.ui";
        }

        // Token: 0x02000079 RID: 121
        public enum KeyEventCode
        {
            // Token: 0x04000421 RID: 1057
            KEYCODE_APP_SWITCH = 187,
            // Token: 0x04000422 RID: 1058
            HOME = 3,
            // Token: 0x04000423 RID: 1059
            BACK,
            // Token: 0x04000424 RID: 1060
            KEYCODE_ENTER = 66,
            // Token: 0x04000425 RID: 1061
            KEYCODE_TAB = 61
        }

        // Token: 0x0200007A RID: 122
        public class URL_CHECK_PROXY
        {
            // Token: 0x04000426 RID: 1062
            public const string URL_CHECK_IP = "http://pro.ip-api.com/json/?key=IwWimzV1FTxXk3v";

            // Token: 0x04000427 RID: 1063
            public const string URL_CHECK_BY_IP = "http://pro.ip-api.com/json/{0}?key=IwWimzV1FTxXk3v";

            // Token: 0x04000428 RID: 1064
            public const string URL_CHECK_IPv4v6 = "http://v4v6.ipv6-test.com/api/myip.php";

            // Token: 0x04000429 RID: 1065
            public const string URL_CHECK_IPv4v6_IFCONFIG = "http://ifconfig.io/ip";

            // Token: 0x0400042A RID: 1066
            public const string URL_CHECK_IPv4v6_API64 = "https://api64.ipify.org";
        }
    }
}
