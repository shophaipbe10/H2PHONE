using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PhoneFarm.Core.Enums
{
    public static class EnumToText
    {
        // Token: 0x0600025B RID: 603 RVA: 0x00013A34 File Offset: 0x00011C34
        public static string GetEnumDescription(this Enum enumValue)
        {
            DescriptionAttribute[] array = (DescriptionAttribute[])enumValue.GetType().GetField(enumValue.ToString()).GetCustomAttributes(typeof(DescriptionAttribute), false);
            bool flag = array.Length == 0;
            string result;
            if (flag)
            {
                result = enumValue.ToString();
            }
            else
            {
                result = array[0].Description;
            }
            return result;
        }

        // Token: 0x0600025C RID: 604 RVA: 0x00013A88 File Offset: 0x00011C88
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
