using H2PHONE.Core.Enums;
using H2PHONE.Core.Helpers;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Services.ADB;
using H2PHONE.Core.Services.Script;
using Constants = H2PHONE.Core.Enums.Constants;

namespace H2PHONE.Core.Services.Devices
{
    public class DeviceChangeService
    {
        private readonly ConfigurationModel _globalConfig = new();

        public async Task ChangeAsync(
            DeviceModel deviceModel,
            DeviceModel tempInfo,
            DeviceConfigModel deviceConfigModel,
            bool resetFactory,
            Func<DeviceActionStatus, string?, Task>? onStatusChanged = null
        )
        {
            string deviceId = deviceModel.DeviceId;
            try
            {
                
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new Exception("DeviceId không hợp lệ");
            }

            if (deviceModel.PhoneType == PhoneType.Unknow)
            {
                ADBService.GetPhoneTypeV2(deviceModel.DeviceId, deviceModel.Status);
            }

            tempInfo.PhoneType = deviceModel.PhoneType;
            tempInfo.DeviceId = deviceModel.DeviceId;

            if (!deviceConfigModel.IsFakeLocation)
            {
                tempInfo.Longitude = string.Empty;
                tempInfo.Latitude = string.Empty;
            }

            if (deviceModel.PhoneType == PhoneType.Unknow)
            {
                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Idle, "Không xác định được thiết bị");
                return;
            }

            deviceModel.GmailInfo = null;
            deviceModel.IsCloseRequired = _globalConfig.IsAutoCloseRemote;

            if (deviceModel.Status != DeviceStatus.Recovery)
            {
                if (deviceConfigModel.IsRemoveGGAccountOnChanger)
                {
                    await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.LogoutGmail);
                    await RemoveAccountFromDeviceAsync(deviceModel);
                }

                ADBService.DisableWifi(
                    _globalConfig.IsTurnOffWifiBeforeChange,
                    _globalConfig.IsTurnOnWifiWhenPhoneBooted,
                    deviceId
                );

                if (!string.IsNullOrWhiteSpace(tempInfo.Timezone))
                {
                    ADBService.SetTimezone(deviceId, tempInfo.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(tempInfo.Language))
                {
                    ADBService.SetLocale(
                        deviceId,
                        tempInfo.Language,
                        tempInfo.LocaleLanguage,
                        tempInfo.LocaleCountry
                    );
                }

                ADBService.SetScreenLock(deviceId, _globalConfig.ScreenLock == 1);

                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Wipe);

                ADBService.WipePackagesBeforeChangeInfo(
                    GetChangePackages(deviceConfigModel),
                    deviceModel.DeviceId,
                    deviceConfigModel.IsNotWipeGGAccountOnChanger
                );

                await Task.Delay(3000);

                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.RebootRecovery);

                ADBService.ChangeToRecoveryMode(deviceId);

                if (IsPixelDevice(deviceModel))
                {
                    await Task.Delay(4500);
                }

                do
                {
                    await Task.Delay(1500);

                    ADBService.MountFolderBeforeChange(
                        deviceId,
                        !IsPixelDevice(deviceModel)
                    );
                }
                while (!ADBService.IsSystemMounted(deviceModel));
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.SaveInfo);

            string twrpVersion = ADBService.getTWRPVersion(deviceId);

            bool invalidTwrp =
                deviceModel.PhoneType == PhoneType.SamsungS9 &&
                !twrpVersion.Equals("3.4.0-0");

            if (invalidTwrp)
            {
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    DeviceActionStatus.Idle,
                    $"TWRP {twrpVersion}, Yêu cầu 3.4.0-0"
                );

                return;
            }

            SaveDeviceInfoByPhoneType(deviceModel, tempInfo, deviceConfigModel);

            if (resetFactory)
            {
                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.ResetFactory);
                ADBService.resetFactoryInTWRP(deviceId, deviceModel.OriginOS);
            }
            else
            {
                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Wipe);

                string workFolder = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    deviceModel.DeviceId
                );

                if (!deviceConfigModel.IsNotWipeGGAccountOnChanger)
                {
                    ADBService.cleanGMSPackagesAndAccounts(
                        deviceModel.DeviceId,
                        deviceModel.OriginOS,
                        workFolder,
                        _globalConfig.IsDeepCleanGoogleData
                    );
                }
                else
                {
                    ADBService.cleanSystemData(
                        deviceModel.DeviceId,
                        deviceModel.OriginOS,
                        workFolder,
                        _globalConfig.IsDeepCleanGoogleData
                    );
                }

                ADBService.WipePackagesInTWRPAfterChangeInfo(
                    GetChangePackages(deviceConfigModel),
                    deviceModel.DeviceId
                );

                if (
                    deviceConfigModel.IsUnInstallOnChanger &&
                    deviceConfigModel.Uninstall_Packages.Length != 0
                )
                {
                    foreach (string pkg in deviceConfigModel.Uninstall_Packages)
                    {
                        if (!string.IsNullOrWhiteSpace(pkg))
                        {
                            ADBService.UninstallPackageInTWRP(
                                pkg,
                                deviceId,
                                deviceModel.OriginOS
                            );
                        }
                    }
                }
            }

            deviceModel.GoogleEmail = string.Empty;

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Rebooting);

            ADBService.updateSettingsInTWRP(
                deviceId,
                _globalConfig.IsTurnOnWifiWhenPhoneBooted,
                tempInfo.Model,
                tempInfo.AndroidId,
                _globalConfig.ScreenLock
            );

            ADBService.resetSEContext("/data/system", deviceId);
            ADBService.resetSEContext("/data/data/com.android.providers.settings/*", deviceId);

            await Task.Delay(300);

            ADBService.restartDevice(deviceId);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.WaitingForOnline);

            await WaitDeviceOnlineAsync(deviceId, 180);

            await Task.Delay(5000);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.InstallApk);

            await InstallApkIfNeeded(deviceId, onStatusChanged);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.SaveInfo);

            ADBService.enablePackage(
                Constants.PackageName.VENDING,
                !_globalConfig.IsDisableChPlay,
                deviceId
            );

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.WaitingDeviceReady);

            await Task.Delay(35000);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.DeviceOnline);
            }
            finally
            {
                ADBService.DeleteTempFolder(deviceId);

            }

        }

        private static async Task WaitDeviceOnlineAsync(string deviceId, int timeoutSeconds)
        {
            int timeoutCounter = timeoutSeconds;

            while (timeoutCounter > 0)
            {
                try
                {
                    if (ADBService.isLoadCompleted(deviceId) || ADBService.isLoadCompleted2(deviceId))
                    {
                        return;
                    }
                }
                catch
                {
                    // Device chưa online thì ADB có thể lỗi, bỏ qua và chờ tiếp
                }

                await Task.Delay(1000);
                timeoutCounter--;
            }

            throw new Exception("TimeOut");
        }

     

        private static string[] GetChangePackages(DeviceConfigModel deviceConfigModel)
        {
            string[] wipePackages = deviceConfigModel.Wipe_Packages ?? Array.Empty<string>();
            string[] uninstallPackages = deviceConfigModel.Uninstall_Packages ?? Array.Empty<string>();

            return wipePackages
                .Concat(uninstallPackages)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToArray();
        }

        private static void SaveDeviceInfoByPhoneType(
            DeviceModel deviceModel,
            DeviceModel tempInfo,
            DeviceConfigModel deviceConfigModel
        )
        {
            if (deviceModel.PhoneType == PhoneType.SamsungS9)
            {
                ADBService.SaveS9DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.SamsungS9New)
            {
                ADBService.SaveS9NewAndroid12DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress,
                    deviceConfigModel.IsChangeTimeZone
                );
            }
            else if (IsPixelDevice(deviceModel))
            {
                ADBService.SavePixelDeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.XiaoMiA1)
            {
                ADBService.SaveAndr9DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.XiaoMiA1New)
            {
                ADBService.SaveA1Android10DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.SamsungS7)
            {
                ADBService.SaveS7Android10DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
        }

        private async Task InstallApkIfNeeded(
            string deviceId,
            Func<DeviceActionStatus, string?, Task>? onStatusChanged = null
        )
        {
            if (string.IsNullOrWhiteSpace(_globalConfig.ApkPath))
            {
                return;
            }

            if (!Directory.Exists(_globalConfig.ApkPath))
            {
                return;
            }

            string[] files = Directory.GetFiles(_globalConfig.ApkPath, "*.apk");

            if (files.Length == 0)
            {
                return;
            }

            while (!ADBService.isLoadCompleted2(deviceId))
            {
                await Task.Delay(500);
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.InstallApk);

            ADBService.InstallPackages(files, deviceId);
        }

        private static async Task RemoveAccountFromDeviceAsync(DeviceModel device)
        {
            string deviceId = device.DeviceId;

            string country = ADBService.GetCountry(deviceId);

            string text = country.ToUpper().Equals("VN")
                ? "Tài khoản"
                : "Accounts";

            string text2 = country.ToUpper().Equals("VN")
                ? "Xóa tài khoản"
                : "Remove account";

            List<string> allGoogleAccount = ADBService.getAllGoogleAccount(deviceId);

            if (allGoogleAccount != null && allGoogleAccount.Count > 0)
            {
                ADBService.ForceStopPackage("com.google.android.gms", deviceId);
                ADBService.openClassName("android.settings.SETTINGS", deviceId);

                await Task.Delay(1000);

                ADBService.inputSwipeEvent(555, 1755, 555, 855, 80, deviceId);
                ADBService.inputSwipeEvent(555, 1755, 555, 855, 80, deviceId);

                ScriptOperatorService.touchByText(text, deviceId);

                await Task.Delay(500);

                foreach (string account in allGoogleAccount)
                {
                    if (ScriptOperatorService.touchByText(account, deviceId))
                    {
                        ScriptOperatorService.touchByText(text2, deviceId);

                        await Task.Delay(500);

                        ScriptOperatorService.touchByText(text2, deviceId);

                        await Task.Delay(2000);
                    }
                }
            }

            ScriptOperatorService.key("HOME", deviceId);
        }

        private static bool IsPixelDevice(DeviceModel device)
        {
            return device.PhoneType - PhoneType.Pixel3a <= 5;
        }
    }
}