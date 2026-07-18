using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SQLite;
using PhoneFarm.Core.Models.Devices;

namespace PhoneFarm.Core.Database
{
    public class SqliteProcess
    {

        private static List<int> deviceIds = new List<int>();


        private static object lockObject = new object();

        private static int randomId = 0;
        public static DeviceModel GetDataV2Async(string serialNo, string brand = "", string model = "", string release = "")
        {
            object obj = SqliteProcess.lockObject;
            lock (obj)
            {
                Random random = new Random();
                int index = random.Next(0, SqliteProcess.deviceIds.Count);
                SqliteProcess.randomId = SqliteProcess.deviceIds[index];
            }
            string value = string.Empty;
            DeviceModel result = new DeviceModel();
            string text = "SELECT json_object('androidId', androidId,'baseband', baseband,'bluetoothMacAddress',bluetoothMacAddress,'board',board,'bootloader',bootloader,'brand',brand,'buildDate',buildDate,'buildDateUtc',buildDateUtc,'buildDescription',buildDescription,'buildDisplayId',buildDisplayId,'buildFlavor',buildFlavor,'buildHost',buildHost,'buildId',buildId,'buildIncremental',buildIncremental,'code',code,'custom_note',custom_note,'fingerprint',fingerprint,'gaid',gaid,'gpu',gpu,'gsf',gsf,'hardware',hardware,'iccid',iccid,'imei',imei,'imei1',imei1,'imsi',imsi,'lat',lat,'lon',lon,'manufacturer',manufacturer,'model',model,'platform',platform,'product',product,'release',release,'safety_net',safety_net,'sdk',sdk,'securityPath',securityPath,'serialNo',serialNo,'simOperatorCountry',simOperatorCountry,'simOperatorName',simOperatorName,'simOperatorNumeric',simOperatorNumeric,'simPhoneNumber',simPhoneNumber,'wifiMacAddress',wifiMacAddress) as json FROM device_data ";
            bool flag2 = false;
            bool flag3 = !string.IsNullOrEmpty(brand);
            if (flag3)
            {
                text += "WHERE";
                text = text + " brand = '" + brand + "'";
                flag2 = true;
            }
            bool flag4 = !string.IsNullOrEmpty(model);
            if (flag4)
            {
                text += (flag2 ? " AND" : " WHERE");
                text = text + " model = '" + model + "'";
                flag2 = true;
            }
            bool flag5 = !string.IsNullOrEmpty(release);
            if (flag5)
            {
                text += (flag2 ? " AND" : " WHERE");
                text = text + " release = '" + release + "'";
                flag2 = true;
            }
            bool flag6 = flag2;
            if (flag6)
            {
                text += " ORDER BY RANDOM() LIMIT 1";
            }
            else
            {
                text = text + "WHERE id = '" + SqliteProcess.randomId.ToString() + "'";
            }
            value = SqliteProcess.ExecuteSelectQueryV2(text, brand, model, release);
            bool flag7 = !string.IsNullOrEmpty(value);
            if (flag7)
            {
                result = JsonConvert.DeserializeObject<DeviceModel>(value);
            }
            return result;
        }

        public static List<int> GetDeviceID()
        {
            SqliteProcess.deviceIds = new List<int>();
            string commandText = "SELECT id FROM device_id";
            using (SQLiteConnection connection = SqliteProcess.GetConnection())
            {
                using (SQLiteCommand sqliteCommand = new SQLiteCommand(commandText, connection))
                {
                    connection.Open();
                    using (SQLiteDataReader sqliteDataReader = sqliteCommand.ExecuteReader())
                    {
                        while (sqliteDataReader.Read())
                        {
                            SqliteProcess.deviceIds.Add(sqliteDataReader.GetInt32(0));
                        }
                    }
                }
            }
            return SqliteProcess.deviceIds;
        }

        public static SQLiteConnection GetConnection()
        {
            string dbPath = Path.Combine(
                AppContext.BaseDirectory,
                "Database",
                "Database.db"
            );

            if (!File.Exists(dbPath))
            {
                throw new FileNotFoundException("Không tìm thấy database: " + dbPath);
            }

            return new SQLiteConnection($"Data Source={dbPath};Version=3;");
        }

        private static string ExecuteSelectQueryV2(string query, string brand = null, string model = null, string release = null)
        {
            using (SQLiteConnection connection = SqliteProcess.GetConnection())
            {
                connection.Open();
                using (SQLiteCommand sqliteCommand = new SQLiteCommand(query, connection))
                {
                    bool flag = !string.IsNullOrEmpty(brand);
                    if (flag)
                    {
                        sqliteCommand.Parameters.AddWithValue("@brand", brand);
                    }
                    bool flag2 = !string.IsNullOrEmpty(model);
                    if (flag2)
                    {
                        sqliteCommand.Parameters.AddWithValue("@model", model);
                    }
                    bool flag3 = !string.IsNullOrEmpty(release);
                    if (flag3)
                    {
                        sqliteCommand.Parameters.AddWithValue("@release", release);
                    }
                    using (SQLiteDataReader sqliteDataReader = sqliteCommand.ExecuteReader())
                    {
                        if (sqliteDataReader.Read())
                        {
                            return sqliteDataReader["json"].ToString();
                        }
                    }
                }
            }
            return null;
        }



        public static SQLiteConnection GetAppConnection()
        {
            string dbPath = Path.Combine(
                AppContext.BaseDirectory,
                "Database",
                "AppData.db"
            );

            if (!File.Exists(dbPath))
            {
                throw new FileNotFoundException("Không tìm thấy database: " + dbPath);
            }

            return new SQLiteConnection($"Data Source={dbPath};Version=3;");
        }
    }
}
