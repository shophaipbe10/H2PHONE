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

                    CreateConfigTable(
                        connection,
                        transaction
                    );

                    CreateProxyDeviceConfigsTable(
                        connection,
                        transaction
                    );

                    EnsureWorkflowColumns(
                        connection,
                        transaction
                    );

                    EnsureConfigColumns(
                        connection,
                        transaction
                    );

                    EnsureProxyDeviceConfigColumns(
                        connection,
                        transaction
                    );

                    CreateWorkflowIndexes(
                        connection,
                        transaction
                    );

                    CreateConfigIndexes(
                        connection,
                        transaction
                    );

                    CreateProxyDeviceConfigIndexes(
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

        private static void CreateWorkflowTable(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS workflow (
                    id TEXT NOT NULL PRIMARY KEY,
                    name TEXT NOT NULL,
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

        private static void CreateConfigTable(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS config (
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

        private static void EnsureConfigColumns(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            EnsureColumn(
                connection,
                transaction,
                tableName: "config",
                columnName: "config_type",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT 'provider'"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "config",
                columnName: "config_json",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT '{}'"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "config",
                columnName: "created_at",
                columnDefinition:
                    "TEXT NOT NULL DEFAULT ''"
            );

            EnsureColumn(
                connection,
                transaction,
                tableName: "config",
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

        private static void CreateConfigIndexes(
            SQLiteConnection connection,
            SQLiteTransaction transaction
        )
        {
            const string configTypeIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_config_config_type
                ON config(config_type);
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