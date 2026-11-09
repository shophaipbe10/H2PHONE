using System.Data.SQLite;

namespace H2PHONE.Core.Database
{
    public static class H2PhoneDBInitializer
    {
        private static readonly object LockObject = new();

        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            lock (LockObject)
            {
                if (_initialized)
                {
                    return;
                }

                using SQLiteConnection connection =
                    SqliteProcess.GetH2PHONEDBConnection();

                connection.Open();

                using SQLiteTransaction transaction =
                    connection.BeginTransaction();

                try
                {
                    CreateWorkflowTable(
                        connection,
                        transaction
                    );

                    CreateWorkflowFolderTable(connection, transaction);

                    CreateProviderConfigTable(
                        connection,
                        transaction
                    );

                    EnsureWorkflowColumns(
                        connection,
                        transaction
                    );

                    SeedWorkflowFolders(connection, transaction);

                    EnsureProviderConfigColumns(
                        connection,
                        transaction
                    );

                    MigrateLegacyConfig(
                        connection,
                        transaction
                    );

                    DropLegacyProxyTables(connection, transaction);

                    CreateWorkflowIndexes(
                        connection,
                        transaction
                    );

                    CreateProviderConfigIndexes(
                        connection,
                        transaction
                    );

                    transaction.Commit();

                    _initialized = true;
                }
                catch
                {
                    transaction.Rollback();

                    throw;
                }
            }
        }

        private static void DropLegacyProxyTables(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            Execute(connection, transaction, "DROP TABLE IF EXISTS proxy;");
            Execute(connection, transaction, "DROP TABLE IF EXISTS proxy_device_configs;");
        }

        private static void CreateWorkflowTable(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS workflow (
                    id TEXT NOT NULL PRIMARY KEY,
                    name TEXT NOT NULL,
                    folder_id TEXT NOT NULL DEFAULT '',
                    sort_order INTEGER NOT NULL DEFAULT 0,
                    nodes_json TEXT NOT NULL DEFAULT '[]',
                    edges_json TEXT NOT NULL DEFAULT '[]',
                    created_at TEXT NOT NULL,
                    updated_at TEXT NOT NULL
                );
            ";

            Execute(
                connection,
                transaction,
                sql
            );
        }

        private static void CreateWorkflowFolderTable(SQLiteConnection connection, SQLiteTransaction transaction)
        {
            Execute(connection, transaction, @"
                CREATE TABLE IF NOT EXISTS workflow_folder (
                    id TEXT NOT NULL PRIMARY KEY,
                    name TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    sort_order INTEGER NOT NULL DEFAULT 0
                );");
        }

        private static void SeedWorkflowFolders(SQLiteConnection connection, SQLiteTransaction transaction)
        {
            using SQLiteCommand countCommand = new(
                "SELECT COUNT(*) FROM workflow_folder", connection, transaction);
            if (Convert.ToInt32(countCommand.ExecuteScalar()) == 0)
                Execute(connection, transaction, @"
                INSERT INTO workflow_folder (id, name, sort_order) VALUES
                    ('main', 'Luồng chính', 0),
                    ('sub', 'Luồng phụ', 1),
                    ('system', 'Luồng hệ thống', 2),
                    ('archive', 'Bản thử hoặc cũ', 3);");

        }

        private static void CreateProviderConfigTable(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS provider_config (
                    id TEXT NOT NULL PRIMARY KEY,
                    config_type TEXT NOT NULL,
                    config_json TEXT NOT NULL DEFAULT '{}',
                    created_at TEXT NOT NULL,
                    updated_at TEXT NOT NULL
                );
            ";

            Execute(
                connection,
                transaction,
                sql
            );
        }

        private static void CreateProxyDeviceConfigsTable(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS proxy (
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

            Execute(
                connection,
                transaction,
                sql
            );
        }

        private static void EnsureWorkflowColumns(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            EnsureColumn(connection, transaction, "workflow", "folder_id", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, transaction, "workflow", "sort_order", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(
                connection,
                transaction,
                tableName: "workflow",
                columnName: "nodes_json",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT '[]'"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "workflow",
                columnName: "edges_json",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT '[]'"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "workflow",
                columnName: "created_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "workflow",
                columnName: "updated_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );
        }

        private static void EnsureProviderConfigColumns(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            EnsureColumn(
                connection,
                transaction,
                tableName: "provider_config",
                columnName: "config_type",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT 'provider'"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "provider_config",
                columnName: "config_json",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT '{}'"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "provider_config",
                columnName: "created_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "provider_config",
                columnName: "updated_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );
        }

        private static void
            EnsureProxyDeviceConfigColumns(
                SQLiteConnection connection,
                SQLiteTransaction transaction
            )
        {
            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "device_id",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "provider_id",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "provider_api_key_id",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "proxy",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "note",
                columnDefinition:
                    "TEXT NULL"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "enabled",
                columnDefinition:
                    "INTEGER NOT NULL DEFAULT 1"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "created_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName:
                    "proxy",
                columnName:
                    "updated_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );
        }

        private static void CreateWorkflowIndexes(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string nameIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_workflow_name
                ON workflow(name);
            ";

            Execute(
                connection,
                transaction,
                nameIndexSql
            );

            const string updatedAtIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_workflow_updated_at
                ON workflow(updated_at);
            ";

            Execute(
                connection,
                transaction,
                updatedAtIndexSql
            );
        }

        private static void MigrateLegacyProxyDeviceConfigs(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string legacyTableName =
                "proxy_device_configs";

            if (!TableExists(
                connection,
                transaction,
                legacyTableName
            ))
            {
                return;
            }

            EnsureColumn(
                connection,
                transaction,
                legacyTableName,
                "provider_api_key_id",
                "TEXT NOT NULL DEFAULT ''"
            );

            const string migrateSql = @"
                INSERT INTO proxy (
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
                SELECT
                    legacy.id,
                    legacy.device_id,
                    legacy.provider_id,
                    legacy.provider_api_key_id,
                    legacy.proxy,
                    legacy.note,
                    legacy.enabled,
                    legacy.created_at,
                    legacy.updated_at
                FROM proxy_device_configs AS legacy
                WHERE legacy.rowid = (
                    SELECT MIN(same_id.rowid)
                    FROM proxy_device_configs AS same_id
                    WHERE same_id.id = legacy.id
                )
                AND legacy.rowid = (
                    SELECT MIN(same_device.rowid)
                    FROM proxy_device_configs AS same_device
                    WHERE same_device.device_id = legacy.device_id
                        COLLATE NOCASE
                )
                AND NOT EXISTS (
                    SELECT 1
                    FROM proxy AS current
                    WHERE current.id = legacy.id
                        OR current.device_id = legacy.device_id
                            COLLATE NOCASE
                );
            ";

            Execute(
                connection,
                transaction,
                migrateSql
            );

            Execute(
                connection,
                transaction,
                "DROP TABLE proxy_device_configs;"
            );
        }

        private static void MigrateLegacyConfig(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string legacyTableName = "config";

            if (!TableExists(
                connection,
                transaction,
                legacyTableName
            ))
            {
                return;
            }

            EnsureColumn(
                connection,
                transaction,
                legacyTableName,
                "config_type",
                "TEXT NOT NULL DEFAULT 'provider'"
            );

            EnsureColumn(
                connection,
                transaction,
                legacyTableName,
                "config_json",
                "TEXT NOT NULL DEFAULT '{}'"
            );

            EnsureColumn(
                connection,
                transaction,
                legacyTableName,
                "created_at",
                "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                legacyTableName,
                "updated_at",
                "TEXT NOT NULL DEFAULT ''"
            );

            const string migrateSql = @"
                INSERT INTO provider_config (
                    id,
                    config_type,
                    config_json,
                    created_at,
                    updated_at
                )
                SELECT
                    legacy.id,
                    legacy.config_type,
                    legacy.config_json,
                    legacy.created_at,
                    legacy.updated_at
                FROM config AS legacy
                WHERE legacy.rowid = (
                    SELECT MIN(same_id.rowid)
                    FROM config AS same_id
                    WHERE same_id.id = legacy.id
                )
                AND legacy.rowid = (
                    SELECT MIN(same_type.rowid)
                    FROM config AS same_type
                    WHERE same_type.config_type = legacy.config_type
                        COLLATE NOCASE
                )
                AND NOT EXISTS (
                    SELECT 1
                    FROM provider_config AS current
                    WHERE current.id = legacy.id
                        OR current.config_type = legacy.config_type
                            COLLATE NOCASE
                );
            ";

            Execute(
                connection,
                transaction,
                migrateSql
            );

            Execute(
                connection,
                transaction,
                "DROP TABLE config;"
            );
        }

        private static void CreateProviderConfigIndexes(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string configTypeIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_provider_config_config_type
                ON provider_config(config_type);
            ";

            Execute(
                connection,
                transaction,
                configTypeIndexSql
            );
        }

        private static void
            CreateProxyDeviceConfigIndexes(
                SQLiteConnection connection,
                SQLiteTransaction transaction
            )
        {
            const string deviceIdIndexSql = @"
                CREATE UNIQUE INDEX IF NOT EXISTS
                    ux_proxy_device_configs_device_id
                ON proxy(
                    device_id COLLATE NOCASE
                );
            ";

            Execute(
                connection,
                transaction,
                deviceIdIndexSql
            );

            const string providerIdIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_proxy_device_configs_provider_id
                ON proxy(
                    provider_id
                );
            ";

            Execute(
                connection,
                transaction,
                providerIdIndexSql
            );

            const string providerApiKeyIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_proxy_device_configs_provider_api_key_id
                ON proxy(
                    provider_api_key_id
                );
            ";

            Execute(
                connection,
                transaction,
                providerApiKeyIndexSql
            );

            const string enabledIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_proxy_device_configs_enabled
                ON proxy(
                    enabled
                );
            ";

            Execute(
                connection,
                transaction,
                enabledIndexSql
            );
        }

        private static void EnsureColumn(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string tableName,
            string columnName,
            string columnDefinition
        )
        {
            if (
                ColumnExists(
                    connection,
                    transaction,
                    tableName,
                    columnName
                )
            )
            {
                return;
            }

            string sql =
                $"ALTER TABLE {tableName} " +
                $"ADD COLUMN {columnName} " +
                $"{columnDefinition};";

            Execute(
                connection,
                transaction,
                sql
            );
        }

        private static bool ColumnExists(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string tableName,
            string columnName
        )
        {
            string sql =
                $"PRAGMA table_info({tableName});";

            using SQLiteCommand command =
                new(
                    sql,
                    connection,
                    transaction
                );

            using SQLiteDataReader reader =
                command.ExecuteReader();

            while (reader.Read())
            {
                string currentColumnName =
                    reader["name"]?.ToString()
                    ?? string.Empty;

                if (
                    string.Equals(
                        currentColumnName,
                        columnName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TableExists(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string tableName
        )
        {
            const string sql = @"
                SELECT 1
                FROM sqlite_master
                WHERE type = 'table'
                    AND name = @table_name COLLATE NOCASE
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new(
                    sql,
                    connection,
                    transaction
                );

            command.Parameters.AddWithValue(
                "@table_name",
                tableName
            );

            return command.ExecuteScalar() != null;
        }

        private static void Execute(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string sql
        )
        {
            using SQLiteCommand command =
                new(
                    sql,
                    connection,
                    transaction
                );

            command.ExecuteNonQuery();
        }
    }
}
