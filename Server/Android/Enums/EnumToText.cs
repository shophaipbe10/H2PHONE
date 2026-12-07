using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace H2.Server.Android.Enums
{
    public static class EnumToText
    {
        public static string GetEnumDescription(this Enum enumValue)
        {
            DescriptionAttribute[] descriptionAttributes = (DescriptionAttribute[])enumValue.GetType().GetField(enumValue.ToString())!.GetCustomAttributes(typeof(DescriptionAttribute), false);
            bool hasNoDescription = descriptionAttributes.Length == 0;
            string result;
            if (hasNoDescription)
            {
                result = enumValue.ToString();
            }
            else
            {
                result = descriptionAttributes[0].Description;
            }
            return result;
        }
        public static bool IsEnableActionOnTabView(DeviceActionStatus actionStatus)
        {
            bool result;
            switch (actionStatus)
            {
                case DeviceActionStatus.Idle:
                case DeviceActionStatus.RandomInfoSuccess:
                case DeviceActionStatus.RandomInfoFail:
                case DeviceActionStatus.SaveInfoSuccess:
                case DeviceActionStatus.SaveInfoFail:
                case DeviceActionStatus.RebootFailed:
                case DeviceActionStatus.ChangeSimSucess:
                case DeviceActionStatus.ChangeSimFailed:
                case DeviceActionStatus.BackUpSuccess:
                case DeviceActionStatus.BackUpFailed:
                case DeviceActionStatus.RestoreSuccess:
                case DeviceActionStatus.RestoreFailed:
                    result = true;
                    break;
                case DeviceActionStatus.RandomInfo:
                case DeviceActionStatus.SaveInfo:
                case DeviceActionStatus.ResetFactory:
                case DeviceActionStatus.Wipe:
                case DeviceActionStatus.Clear:
                case DeviceActionStatus.Rebooting:
                case DeviceActionStatus.RebootRecovery:
                case DeviceActionStatus.RemoveScreenLock:
                case DeviceActionStatus.ChangeSim:
                case DeviceActionStatus.BackUp:
                case DeviceActionStatus.Restore:
                case DeviceActionStatus.LoginGmail:
                case DeviceActionStatus.TopUpGame:
                case DeviceActionStatus.LogoutGmail:
                case DeviceActionStatus.ChangeLocation:
                case DeviceActionStatus.FixWallet:
                case DeviceActionStatus.SettingSocks:
                case DeviceActionStatus.InstallApk:
                    result = false;
                    break;
                default:
                    result = true;
                    break;
            }
            return result;
        }
    }
}
