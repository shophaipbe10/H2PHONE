using H2PHONE.Core.Database;
using H2PHONE.Core.Models.Devices;
using H2PHONE.Core.Services.Devices;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace H2PHONE.Core.Models.RandomInfo
{
    public class PhoneDataOffline
    {
        private List<int> lstDevices = new List<int>();
        private readonly DeviceSqliteService
           _deviceSqliteService;

        public PhoneDataOffline(
            DeviceSqliteService deviceSqliteService
        )
        {
            _deviceSqliteService =
                deviceSqliteService;
        }
        private string FixSecurityPatch(string? securityPatch)
        {
            if (!string.IsNullOrEmpty(securityPatch) &&
                Regex.IsMatch(securityPatch, "^\\d{4}-\\d{2}-\\d{2}"))
            {
                return securityPatch;
            }

            return "2020-10-05";
        }

        public void ListDeviceID()
        {
            this.lstDevices = _deviceSqliteService.GetDeviceID() ?? new List<int>();
        }

        public async Task<DeviceModel?> GetRandomSamsungDeviceV2New(
            string serialNo,
            string brand = "",
            string model = "",
            string release = "",
            string safetyNetStr = ""
        )
        {
            return await Task.Run(() =>
            {
                if (this.lstDevices == null || this.lstDevices.Count == 0)
                {
                    this.ListDeviceID();
                }

                DeviceModel? deviceModel = _deviceSqliteService.GetDataV2Async(
                    serialNo,
                    brand?.Trim() ?? string.Empty,
                    model?.Trim() ?? string.Empty,
                    release?.Trim() ?? string.Empty
                );

                if (deviceModel == null)
                {
                    Debug.WriteLine("Random SQL result: NULL");
                    return null;
                }

                deviceModel.SerialNo = serialNo;

                if (!string.IsNullOrEmpty(safetyNetStr))
                {
                    deviceModel.PassSafetyNetStr = safetyNetStr;
                }

                deviceModel.SecurityPath = this.FixSecurityPatch(deviceModel.SecurityPath);
                

              
                return deviceModel;
            });
        }

        public async Task<LicensesModel> GetActiveLicensesBySerialNo(string serialNo = "")
        {
            return await Task.Run(() =>
            {
                return new LicensesModel
                {
                    Licenses = new List<License>
                    {
                        new License
                        {
                            SerialNo = serialNo,
                            Email = "H2PHONE@haidev.com",
                            Type = "DEV",
                            DurationInDay = 7,
                            DateStart = DateTimeOffset.Now.ToUnixTimeMilliseconds(),
                            DateEnd = DateTimeOffset.Now.AddDays(7).ToUnixTimeMilliseconds(),
                            Model = "H2PHONE"
                        }
                    }
                };
            });
        }
    }
}