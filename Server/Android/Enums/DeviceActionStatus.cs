using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Enums
{
    public enum DeviceActionStatus
    {
        [Description("Idle")]
        Idle,
        [Description("Processing Random Info...")]
        RandomInfo,
        [Description("Random Info Successfully")]
        RandomInfoSuccess,
        [Description("Random Info Failed")]
        RandomInfoFail,
        [Description("Saving Info Change...")]
        SaveInfo,
        [Description("Saved Info Successfully")]
        SaveInfoSuccess,
        [Description("Saved Info Failed")]
        SaveInfoFail,
        [Description("Factory Resetting...")]
        ResetFactory,
        [Description("Wiping Data...")]
        Wipe,
        [Description("Clearing Data...")]
        Clear,
        [Description("Rebooting...")]
        Rebooting,
        [Description("Waiting device online...")]
        WaitingForOnline,
        [Description("Device Change Online")]
        DeviceOnline,
        [Description("Waiting device ready...")]
        WaitingDeviceReady,
        [Description("Rebooting to recovery...")]
        RebootRecovery,
        [Description("Removing screen lock...")]
        RemoveScreenLock,
        [Description("Disconnected to device")]
        RebootFailed,
        [Description("Changing SIM...")]
        ChangeSim,
        [Description("Changed SIM Successfully")]
        ChangeSimSucess,
        [Description("Changed SIM failed")]
        ChangeSimFailed,
        [Description("Backup data...")]
        BackUp,
        [Description("Backup successfully")]
        BackUpSuccess,
        [Description("Backup failed")]
        BackUpFailed,
        [Description("Restoring data...")]
        Restore,
        [Description("Restore data successfully")]
        RestoreSuccess,
        [Description("Restore data failed")]
        RestoreFailed,
        [Description("Logging gmail...")]
        LoginGmail,
        [Description("TopUp Game...")]
        TopUpGame,
        [Description("Logged out gmail...")]
        LogoutGmail,
        [Description("Changing location...")]
        ChangeLocation,
        [Description("Fixing wallet...")]
        FixWallet,
        [Description("Setting SOCKS5...")]
        SettingSocks,
        [Description("Installing APK...")]
        InstallApk
    }
}
