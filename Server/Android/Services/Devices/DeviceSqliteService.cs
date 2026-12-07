using H2.Server.Android.Database;
using H2.Server.Android.Models.Devices;
using System.Text.Json;
using System.Data.SQLite;
using System.Text;

namespace H2.Server.Android.Services.Devices
{
    public sealed class DeviceSqliteService
    {
        private const string SelectDeviceJsonSql = @"
            SELECT json_object(
                'androidId', d.androidId,
                'baseband', d.baseband,
                'bluetoothMacAddress', d.bluetoothMacAddress,
                'board', d.board,
                'bootloader', d.bootloader,
                'brand', d.brand,
                'buildDate', d.buildDate,
                'buildDateUtc', d.buildDateUtc,
                'buildDescription', d.buildDescription,
                'buildDisplayId', d.buildDisplayId,
                'buildFlavor', d.buildFlavor,
                'buildHost', d.buildHost,
                'buildId', d.buildId,
                'buildIncremental', d.buildIncremental,
                'code', d.code,
                'custom_note', d.custom_note,
                'fingerprint', d.fingerprint,
                'gaid', d.gaid,
                'gpu', d.gpu,
                'gsf', d.gsf,
                'hardware', d.hardware,
                'iccid', d.iccid,
                'imei', d.imei,
                'imei1', d.imei1,
                'imsi', d.imsi,
                'lat', d.lat,
                'lon', d.lon,
                'manufacturer', d.manufacturer,
                'model', d.model,
                'platform', d.platform,
                'product', d.product,
                'release', d.release,
                'safety_net', d.safety_net,
                'sdk', CAST(d.sdk AS TEXT),
                'securityPath', d.securityPath,
                'serialNo', d.serialNo,
                'simOperatorCountry', d.simOperatorCountry,
                'simOperatorName', d.simOperatorName,
                'simOperatorNumeric', d.simOperatorNumeric,
                'simPhoneNumber', d.simPhoneNumber,
                'wifiMacAddress', d.wifiMacAddress
            ) AS json
            FROM device_data d
        ";


        public DeviceModel GetDataV2Async(
            string serialNo,
            string brand = "",
            string model = "",
            string release = ""
        )
        {
            using SQLiteConnection connection =
                SqliteProcess.GetDeviceConnection();

            connection.Open();

            using SQLiteCommand command =
                connection.CreateCommand();

            List<string> conditions = new();

            AddFilter(
                command,
                conditions,
                "d.brand",
                "@brand",
                brand
            );

            AddFilter(
                command,
                conditions,
                "d.model",
                "@model",
                model
            );

            AddFilter(
                command,
                conditions,
                "d.release",
                "@release",
                release
            );

            StringBuilder query =
                new(SelectDeviceJsonSql);

            if (conditions.Count > 0)
            {
                query.Append(" WHERE ");

                query.Append(
                    string.Join(
                        " AND ",
                        conditions
                    )
                );

                query.Append(
                    " ORDER BY RANDOM() LIMIT 1;"
                );
            }
            else
            {
                query.Append(@"
                    WHERE d.id = (
                        SELECT id
                        FROM device_id
                        ORDER BY RANDOM()
                        LIMIT 1
                    )
                    LIMIT 1;
                ");
            }

            command.CommandText =
                query.ToString();

            object? value =
                command.ExecuteScalar();

            string json =
                value?.ToString()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(json))
            {
                return new DeviceModel();
            }

            DeviceModel result =
                JsonSerializer.Deserialize<DeviceModel>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }
                )
                ?? new DeviceModel();


            return result;
        }

        public List<int> GetDeviceID()
        {
            const string sql = @"
                SELECT id
                FROM device_id;
            ";

            using SQLiteConnection connection =
                SqliteProcess.GetDeviceConnection();

            connection.Open();

            using SQLiteCommand command =
                new(
                    sql,
                    connection
                );

            using SQLiteDataReader reader =
                command.ExecuteReader();

            List<int> deviceIds = new();

            while (reader.Read())
            {
                deviceIds.Add(
                    reader.GetInt32(0)
                );
            }

            return deviceIds;
        }

        private static void AddFilter(
            SQLiteCommand command,
            List<string> conditions,
            string columnName,
            string parameterName,
            string? value
        )
        {
            string normalizedValue =
                value?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(normalizedValue))
            {
                return;
            }

            conditions.Add(
                $"{columnName} = {parameterName}"
            );

            command.Parameters.AddWithValue(
                parameterName,
                normalizedValue
            );
        }
    }
}
