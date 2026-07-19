using H2PHONE.Core.Database;
using H2PHONE.Core.Models.Proxy;
using System.Data.SQLite;

namespace H2PHONE.Core.Services.Proxy
{
    public sealed class ProxySqliteService
    {
        private readonly SemaphoreSlim _lock = new(1, 1);

        public async Task<List<ProxyDeviceConfig>> GetAllAsync()
        {
            await _lock.WaitAsync();

            try
            {
                using SQLiteConnection connection =
                    SqliteProcess.GetH2PHONEDBConnection();

                connection.Open();

                EnsureTable(connection);

                const string sql = @"
                    SELECT
                        id,
                        device_id,
                        provider_id,
                        provider_api_key_id,
                        proxy,
                        note,
                        enabled
                    FROM proxy_device_configs
                    ORDER BY device_id COLLATE NOCASE;
                ";

                using SQLiteCommand command =
                    new(sql, connection);

                using SQLiteDataReader reader =
                    command.ExecuteReader();

                List<ProxyDeviceConfig> result = new();

                while (reader.Read())
                {
                    result.Add(Map(reader));
                }

                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<ProxyDeviceConfig?> GetByDeviceIdAsync(
            string deviceId
        )
        {
            await _lock.WaitAsync();

            try
            {
                using SQLiteConnection connection =
                    SqliteProcess.GetH2PHONEDBConnection();

                connection.Open();

                EnsureTable(connection);

                return GetByDeviceIdInternal(
                    connection,
                    deviceId
                );
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<ProxyDeviceConfig> SaveAsync(
            ProxyDeviceConfig request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            await _lock.WaitAsync();

            try
            {
                using SQLiteConnection connection =
                    SqliteProcess.GetH2PHONEDBConnection();

                connection.Open();

                EnsureTable(connection);

                using SQLiteTransaction transaction =
                    connection.BeginTransaction();

                try
                {
                    bool existed =
                        ExistsByIdInternal(
                            connection,
                            transaction,
                            request.Id
                        );

                    string now =
                        DateTime.UtcNow.ToString("O");

                    if (existed)
                    {
                        UpdateInternal(
                            connection,
                            transaction,
                            request,
                            now
                        );
                    }
                    else
                    {
                        InsertInternal(
                            connection,
                            transaction,
                            request,
                            now
                        );
                    }

                    transaction.Commit();

                    return request;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool> DeleteAsync(
            string id
        )
        {
            await _lock.WaitAsync();

            try
            {
                using SQLiteConnection connection =
                    SqliteProcess.GetH2PHONEDBConnection();

                connection.Open();

                EnsureTable(connection);

                const string sql = @"
                    DELETE FROM proxy_device_configs
                    WHERE id = @id;
                ";

                using SQLiteCommand command =
                    new(sql, connection);

                command.Parameters.AddWithValue(
                    "@id",
                    id
                );

                return command.ExecuteNonQuery() > 0;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<int> DeleteByProviderIdAsync(
            string providerId
        )
        {
            await _lock.WaitAsync();

            try
            {
                using SQLiteConnection connection =
                    SqliteProcess.GetH2PHONEDBConnection();

                connection.Open();

                EnsureTable(connection);

                const string sql = @"
                    DELETE FROM proxy_device_configs
                    WHERE provider_id = @provider_id COLLATE NOCASE;
                ";

                using SQLiteCommand command =
                    new(sql, connection);

                command.Parameters.AddWithValue(
                    "@provider_id",
                    providerId
                );

                return command.ExecuteNonQuery();
            }
            finally
            {
                _lock.Release();
            }
        }

        private static ProxyDeviceConfig?
            GetByDeviceIdInternal(
                SQLiteConnection connection,
                string deviceId
            )
        {
            const string sql = @"
                SELECT
                    id,
                    device_id,
                    provider_id,
                    provider_api_key_id,
                    proxy,
                    note,
                    enabled
                FROM proxy_device_configs
                WHERE device_id = @device_id COLLATE NOCASE
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new(sql, connection);

            command.Parameters.AddWithValue(
                "@device_id",
                deviceId
            );

            using SQLiteDataReader reader =
                command.ExecuteReader();

            return reader.Read()
                ? Map(reader)
                : null;
        }

        private static bool ExistsByIdInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string id
        )
        {
            const string sql = @"
                SELECT 1
                FROM proxy_device_configs
                WHERE id = @id
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new(
                    sql,
                    connection,
                    transaction
                );

            command.Parameters.AddWithValue(
                "@id",
                id
            );

            return command.ExecuteScalar() != null;
        }

        private static void InsertInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            ProxyDeviceConfig request,
            string now
        )
        {
            const string sql = @"
                INSERT INTO proxy_device_configs (
                    id,
                    device_id,
                    provider_id,
                    provider_api_key_id,
                    proxy,
                    note,
                    enabled,
                    created_at,
                    updated_at
                )
                VALUES (
                    @id,
                    @device_id,
                    @provider_id,
                    @provider_api_key_id,
                    @proxy,
                    @note,
                    @enabled,
                    @created_at,
                    @updated_at
                );
            ";

            using SQLiteCommand command =
                new(
                    sql,
                    connection,
                    transaction
                );

            AddSaveParameters(
                command,
                request,
                now
            );

            command.Parameters.AddWithValue(
                "@created_at",
                now
            );

            command.ExecuteNonQuery();
        }

        private static void UpdateInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            ProxyDeviceConfig request,
            string now
        )
        {
            const string sql = @"
                UPDATE proxy_device_configs
                SET
                    device_id = @device_id,
                    provider_id = @provider_id,
                    provider_api_key_id = @provider_api_key_id,
                    proxy = @proxy,
                    note = @note,
                    enabled = @enabled,
                    updated_at = @updated_at
                WHERE id = @id;
            ";

            using SQLiteCommand command =
                new(
                    sql,
                    connection,
                    transaction
                );

            AddSaveParameters(
                command,
                request,
                now
            );

            command.ExecuteNonQuery();
        }

        private static void AddSaveParameters(
            SQLiteCommand command,
            ProxyDeviceConfig request,
            string now
        )
        {
            command.Parameters.AddWithValue(
                "@id",
                request.Id
            );

            command.Parameters.AddWithValue(
                "@device_id",
                request.DeviceId
            );

            command.Parameters.AddWithValue(
                "@provider_id",
                request.ProviderId
            );

            command.Parameters.AddWithValue(
                "@provider_api_key_id",
                request.ProviderApiKeyId
            );

            command.Parameters.AddWithValue(
                "@proxy",
                request.Proxy
            );

            command.Parameters.AddWithValue(
                "@note",
                (object?)request.Note
                ?? DBNull.Value
            );

            command.Parameters.AddWithValue(
                "@enabled",
                request.Enabled ? 1 : 0
            );

            command.Parameters.AddWithValue(
                "@updated_at",
                now
            );
        }

        private static ProxyDeviceConfig Map(
            SQLiteDataReader reader
        )
        {
            return new ProxyDeviceConfig
            {
                Id =
                    reader["id"]?.ToString()
                    ?? string.Empty,

                DeviceId =
                    reader["device_id"]?.ToString()
                    ?? string.Empty,

                ProviderId =
                    reader["provider_id"]?.ToString()
                    ?? string.Empty,

                ProviderApiKeyId =
                    reader["provider_api_key_id"]?.ToString()
                    ?? string.Empty,

                Proxy =
                    reader["proxy"]?.ToString()
                    ?? string.Empty,

                Note =
                    reader["note"] == DBNull.Value
                        ? null
                        : reader["note"]?.ToString(),

                Enabled =
                    Convert.ToInt32(
                        reader["enabled"]
                    ) == 1
            };
        }

        private static void EnsureTable(
            SQLiteConnection connection
        )
        {
            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS
                    proxy_device_configs (
                        id TEXT NOT NULL PRIMARY KEY,
                        device_id TEXT NOT NULL,
                        provider_id TEXT NOT NULL,
                        provider_api_key_id TEXT NOT NULL DEFAULT '',
                        proxy TEXT NOT NULL DEFAULT '',
                        note TEXT NULL,
                        enabled INTEGER NOT NULL DEFAULT 1,
                        created_at TEXT NOT NULL,
                        updated_at TEXT NOT NULL
                    );
            ";

            using (
                SQLiteCommand createTableCommand =
                    new(
                        createTableSql,
                        connection
                    )
            )
            {
                createTableCommand.ExecuteNonQuery();
            }

            EnsureColumn(
                connection,
                "proxy_device_configs",
                "provider_api_key_id",
                "TEXT NOT NULL DEFAULT ''"
            );

            const string deviceIndexSql = @"
                CREATE UNIQUE INDEX IF NOT EXISTS
                    ux_proxy_device_configs_device_id
                ON proxy_device_configs(
                    device_id COLLATE NOCASE
                );
            ";

            using (
                SQLiteCommand deviceIndexCommand =
                    new(
                        deviceIndexSql,
                        connection
                    )
            )
            {
                deviceIndexCommand.ExecuteNonQuery();
            }

            const string providerIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_proxy_device_configs_provider_id
                ON proxy_device_configs(
                    provider_id
                );
            ";

            using SQLiteCommand providerIndexCommand =
                new(
                    providerIndexSql,
                    connection
                );

            providerIndexCommand.ExecuteNonQuery();
        }

        private static void EnsureColumn(
            SQLiteConnection connection,
            string tableName,
            string columnName,
            string definition
        )
        {
            using SQLiteCommand infoCommand =
                new(
                    $"PRAGMA table_info({tableName});",
                    connection
                );

            using SQLiteDataReader reader =
                infoCommand.ExecuteReader();

            bool existed = false;

            while (reader.Read())
            {
                string name =
                    reader["name"]?.ToString()
                    ?? string.Empty;

                if (
                    string.Equals(
                        name,
                        columnName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    existed = true;
                    break;
                }
            }

            reader.Close();

            if (existed)
            {
                return;
            }

            using SQLiteCommand alterCommand =
                new(
                    $"ALTER TABLE {tableName} " +
                    $"ADD COLUMN {columnName} {definition};",
                    connection
                );

            alterCommand.ExecuteNonQuery();
        }
    }
}
