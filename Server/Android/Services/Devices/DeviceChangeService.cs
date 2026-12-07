using H2.Server.Android.Enums;
using H2.Server.Android.Helpers;
using H2.Server.Android.Models.Devices;
using H2.Server.Android.Services.Adb;
using H2.Server.Android.Services.Script;
using H2.Server.Android.Services.Files;
using Constants = H2.Server.Android.Enums.Constants;

namespace H2.Server.Android.Services.Devices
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

            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new Exception("DeviceId không hợp lệ");
            }

            if (AdbService.IsDeviceInRecovery(deviceId))
            {
                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    DeviceActionStatus.Rebooting,
                    "Thiết bị đang ở Recovery, khởi động lại Android trước khi đổi thông tin"
                );
                AdbService.RestartDevice(deviceId);

                await StatusNotifier.NotifyAsync(
                    onStatusChanged,
                    DeviceActionStatus.WaitingForOnline
                );
                await WaitDeviceOnlineAsync(deviceId, 300);
                await Task.Delay(5000);
                deviceModel.Status = DeviceStatus.Online;
            }
            else if (deviceModel.Status == DeviceStatus.Recovery &&
                (AdbService.IsBootCompleted(deviceId) || AdbService.IsBootAnimationStopped(deviceId)))
            {
                deviceModel.Status = DeviceStatus.Online;
            }

            if (deviceModel.PhoneType == PhoneType.Unknow)
            {
                deviceModel.PhoneType = AdbService.GetPhoneTypeV2(deviceId, deviceModel.Status);
            }

            tempInfo.PhoneType = deviceModel.PhoneType;
            tempInfo.DeviceId = deviceId;

            if (!deviceConfigModel.IsFakeLocation)
            {
                tempInfo.Longitude = string.Empty;
                tempInfo.Latitude = string.Empty;
            }

            if (deviceModel.PhoneType == PhoneType.Unknow)
            {
                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Idle, "Không xác định được thiết bị");
                throw new Exception("Không xác định được thiết bị");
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

                AdbService.DisableWifi(
                    _globalConfig.IsTurnOffWifiBeforeChange,
                    _globalConfig.IsTurnOnWifiWhenPhoneBooted,
                    deviceId
                );

                if (!string.IsNullOrWhiteSpace(tempInfo.Timezone))
                {
                    AdbService.SetTimezone(deviceId, tempInfo.Timezone);
                }

                if (!string.IsNullOrWhiteSpace(tempInfo.Language))
                {
                    AdbService.SetLocale(
                        deviceId,
                        tempInfo.Language,
                        tempInfo.LocaleLanguage,
                        tempInfo.LocaleCountry
                    );
                }

                AdbService.SetScreenLock(deviceId, _globalConfig.ScreenLock == 1);

                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Wipe);

                AdbService.WipePackagesBeforeChangeInfo(
                    GetChangePackages(deviceConfigModel),
                    deviceModel.DeviceId,
                    deviceConfigModel.IsNotWipeGGAccountOnChanger
                );

                await Task.Delay(3000);

                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.RebootRecovery);

                AdbService.ChangeToRecoveryMode(deviceId);

                if (AdbService.IsPixelDevice(deviceModel))
                {
                    await Task.Delay(4500);
                }

                DateTime mountTimeoutAt = DateTime.UtcNow.AddMinutes(5);
                do
                {
                    await Task.Delay(1500);

                    AdbService.MountFolderBeforeChange(
                        deviceId,
                        !AdbService.IsPixelDevice(deviceModel)
                    );

                    if (DateTime.UtcNow >= mountTimeoutAt)
                        throw new TimeoutException(
                            $"Change Device bị kẹt quá 5 phút khi mount /system trong Recovery trên device {deviceId}."
                        );
                }
                while (!AdbService.IsSystemMounted(deviceModel));
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.SaveInfo);

            string twrpVersion = AdbService.GetTWRPVersion(deviceId);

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

                throw new Exception($"TWRP {twrpVersion}, yêu cầu 3.4.0-0");
            }

            SaveDeviceInfoByPhoneType(deviceModel, tempInfo, deviceConfigModel);

            if (resetFactory)
            {
                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.ResetFactory);
                AdbService.ResetFactoryInTWRP(deviceId, deviceModel.OriginOS);
            }
            else
            {
                await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.Wipe);

                string workFolder = AppStoragePathService.Default.GetDevicePath(
                    deviceModel.DeviceId
                );

                if (!deviceConfigModel.IsNotWipeGGAccountOnChanger)
                {
                    AdbService.CleanGMSPackagesAndAccounts(
                        deviceModel.DeviceId,
                        deviceModel.OriginOS,
                        workFolder,
                        _globalConfig.IsDeepCleanGoogleData
                    );
                }
                else
                {
                    AdbService.CleanSystemData(
                        deviceModel.DeviceId,
                        deviceModel.OriginOS,
                        workFolder,
                        _globalConfig.IsDeepCleanGoogleData
                    );
                }

                AdbService.WipePackagesInTWRPAfterChangeInfo(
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
                            AdbService.UninstallPackageInTWRP(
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

            AdbService.UpdateSettingsInTWRP(
                deviceId,
                _globalConfig.IsTurnOnWifiWhenPhoneBooted,
                tempInfo.Model,
                tempInfo.AndroidId,
                _globalConfig.ScreenLock
            );

            AdbService.ResetSEContext("/data/system", deviceId);
            AdbService.ResetSEContext("/data/data/com.android.providers.settings/*", deviceId);

            await Task.Delay(300);

            AdbService.RestartDevice(deviceId);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.WaitingForOnline);

            await WaitDeviceOnlineAsync(deviceId, 180);

            await Task.Delay(5000);

            if (deviceConfigModel.SetMediaVolumeAfterChange)
            {
                await AdbCommandService.ExecuteAdbAsync(
                    deviceId,
                    ["shell", "cmd", "media_session", "volume", "--stream", "3", "--set", "12"]
                );
            }

            // Recovery can restore the old timezone during boot. Apply the
            // requested timezone again once Android is running.
            if (!string.IsNullOrWhiteSpace(tempInfo.Timezone))
            {
                AdbService.SetTimezone(deviceId, tempInfo.Timezone);
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.InstallApk);

            await InstallApkIfNeeded(deviceId, onStatusChanged);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.SaveInfo);

            AdbService.EnablePackage(
                Constants.PackageName.VENDING,
                !_globalConfig.IsDisableChPlay,
                deviceId
            );

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.WaitingDeviceReady);

            await Task.Delay(35000);

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.DeviceOnline);
        }

        private static async Task WaitDeviceOnlineAsync(string deviceId, int timeoutSeconds)
        {
            int timeoutCounter = timeoutSeconds;

            while (timeoutCounter > 0)
            {
                try
                {
                    if (AdbService.IsBootCompleted(deviceId) || AdbService.IsBootAnimationStopped(deviceId))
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
                AdbService.SaveS9DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.SamsungS9New)
            {
                AdbService.SaveS9NewAndroid12DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (AdbService.IsPixelDevice(deviceModel))
            {
                AdbService.SavePixelDeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.XiaoMiA1)
            {
                AdbService.SaveAndr9DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.XiaoMiA1New)
            {
                AdbService.SaveA1Android10DeviceInfo(
                    deviceModel.DeviceId,
                    tempInfo,
                    deviceConfigModel.IsFakeSim,
                    deviceConfigModel.IsFakeWifiMacAddress,
                    deviceConfigModel.IsFakeDeviceMacAddress
                );
            }
            else if (deviceModel.PhoneType == PhoneType.SamsungS7)
            {
                AdbService.SaveS7Android10DeviceInfo(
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

            while (!AdbService.IsBootAnimationStopped(deviceId))
            {
                await Task.Delay(500);
            }

            await StatusNotifier.NotifyAsync(onStatusChanged, DeviceActionStatus.InstallApk);

            AdbService.InstallPackages(files, deviceId);
        }

        private static async Task RemoveAccountFromDeviceAsync(DeviceModel device)
        {
            string deviceId = device.DeviceId;

            string country = AdbService.GetCountry(deviceId);

            string accountsMenuLabel = country.ToUpper().Equals("VN")
                ? "Tài khoản"
                : "Accounts";

            string removeAccountLabel = country.ToUpper().Equals("VN")
                ? "Xóa tài khoản"
                : "Remove account";

            List<string> allGoogleAccount = AdbService.GetAllGoogleAccount(deviceId);

            if (allGoogleAccount != null && allGoogleAccount.Count > 0)
            {
                AdbService.ForceStopPackage("com.google.android.gms", deviceId);
                AdbService.OpenClassName("android.settings.SETTINGS", deviceId);

                await Task.Delay(1000);

                AdbService.Swipe(deviceId, 555, 1755, 555, 855, 80);
                AdbService.Swipe(deviceId, 555, 1755, 555, 855, 80);

                ScriptOperatorService.TouchByText(accountsMenuLabel, deviceId);

                await Task.Delay(500);

                foreach (string account in allGoogleAccount)
                {
                    if (ScriptOperatorService.TouchByText(account, deviceId))
                    {
                        ScriptOperatorService.TouchByText(removeAccountLabel, deviceId);

                        await Task.Delay(500);

                        ScriptOperatorService.TouchByText(removeAccountLabel, deviceId);

                        await Task.Delay(2000);
                    }
                }
            }

            ScriptOperatorService.Key("HOME", deviceId);
        }

    
    }
}
