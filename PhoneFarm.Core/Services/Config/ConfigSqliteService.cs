using PhoneFarm.Core.Database;
using PhoneFarm.Core.Models.Config;
using System.Data.SQLite;
using System.Text.Json;

namespace PhoneFarm.Core.Services.Config
{
    public class ConfigSqliteService
    {
        private const string ConfigType = "provider";

        private readonly SemaphoreSlim _lock = new(1, 1);

        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public async Task<ConfigState> GetAsync()
        {
            await _lock.WaitAsync();

            try
            {
                return GetInternal();
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<ConfigState> SaveAllAsync(
            ConfigState request
        )
        {
            await _lock.WaitAsync();

            try
            {
                if (request == null)
                {
                    throw new Exception(
                        "Dữ liệu cấu hình không hợp lệ"
                    );
                }

                ConfigState config =
                    NormalizeState(request);

                NormalizeConfig(config);
                ValidateConfig(config);
                SortProviders(config);

                SaveInternal(config);

                return config;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<ProxyProvider>
            SaveProxyProviderAsync(
                ProxyProvider request
            )
        {
            await _lock.WaitAsync();

            try
            {
                if (request == null)
                {
                    throw new Exception(
                        "Dữ liệu Proxy Provider không hợp lệ"
                    );
                }

                NormalizeProxyProvider(request);
                ValidateProxyProvider(request);

                ConfigState config = GetInternal();

                UpsertProvider(
                    config.Proxy.Providers,
                    request
                );

                SortProviders(config);
                SaveInternal(config);

                return request;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<GmailProvider>
            SaveGmailProviderAsync(
                GmailProvider request
            )
        {
            await _lock.WaitAsync();

            try
            {
                if (request == null)
                {
                    throw new Exception(
                        "Dữ liệu Gmail Provider không hợp lệ"
                    );
                }

                NormalizeGmailProvider(request);
                ValidateGmailProvider(request);

                ConfigState config = GetInternal();

                UpsertProvider(
                    config.Gmail.Providers,
                    request
                );

                SortProviders(config);
                SaveInternal(config);

                return request;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<PhoneProvider>
            SavePhoneProviderAsync(
                PhoneProvider request
            )
        {
            await _lock.WaitAsync();

            try
            {
                if (request == null)
                {
                    throw new Exception(
                        "Dữ liệu Phone Provider không hợp lệ"
                    );
                }

                NormalizePhoneProvider(request);
                ValidatePhoneProvider(request);

                ConfigState config = GetInternal();

                UpsertProvider(
                    config.Phone.Providers,
                    request
                );

                SortProviders(config);
                SaveInternal(config);

                return request;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<ProxyDeviceConfig>
            SaveProxyDeviceConfigAsync(
                ProxyDeviceConfig request
            )
        {
            await _lock.WaitAsync();

            try
            {
                if (request == null)
                {
                    throw new Exception(
                        "Dữ liệu cấu hình Proxy thiết bị không hợp lệ"
                    );
                }

                NormalizeProxyDeviceConfig(request);
                ValidateProxyDeviceConfig(request);

                ConfigState config = GetInternal();

                bool providerExists =
                    config.Proxy.Providers.Any(
                        provider =>
                            string.Equals(
                                provider.Id,
                                request.ProviderId,
                                StringComparison.OrdinalIgnoreCase
                            )
                    );

                if (!providerExists)
                {
                    throw new Exception(
                        "Proxy Provider không tồn tại"
                    );
                }

                int existedIndex =
                    config.Proxy.DeviceConfigs.FindIndex(
                        item =>
                            string.Equals(
                                item.Id,
                                request.Id,
                                StringComparison.OrdinalIgnoreCase
                            )
                    );

                if (existedIndex >= 0)
                {
                    config.Proxy.DeviceConfigs[
                        existedIndex
                    ] = request;
                }
                else
                {
                    config.Proxy.DeviceConfigs.Add(
                        request
                    );
                }

                SaveInternal(config);

                return request;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool> DeleteProviderAsync(
            string configType,
            string providerId
        )
        {
            await _lock.WaitAsync();

            try
            {
                string normalizedType =
                    configType?.Trim()
                        .ToLowerInvariant()
                    ?? string.Empty;

                string normalizedProviderId =
                    providerId?.Trim()
                    ?? string.Empty;

                if (
                    string.IsNullOrWhiteSpace(
                        normalizedType
                    ) ||
                    string.IsNullOrWhiteSpace(
                        normalizedProviderId
                    )
                )
                {
                    return false;
                }

                ConfigState config = GetInternal();

                bool deleted;

                switch (normalizedType)
                {
                    case "proxy":
                        deleted =
                            config.Proxy.Providers.RemoveAll(
                                provider =>
                                    string.Equals(
                                        provider.Id,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            ) > 0;

                        if (deleted)
                        {
                            config.Proxy.DeviceConfigs.RemoveAll(
                                item =>
                                    string.Equals(
                                        item.ProviderId,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            );
                        }

                        break;

                    case "gmail":
                        deleted =
                            config.Gmail.Providers.RemoveAll(
                                provider =>
                                    string.Equals(
                                        provider.Id,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            ) > 0;

                        break;

                    case "phone":
                        deleted =
                            config.Phone.Providers.RemoveAll(
                                provider =>
                                    string.Equals(
                                        provider.Id,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            ) > 0;

                        break;

                    default:
                        throw new Exception(
                            $"Loại cấu hình không hợp lệ: {configType}"
                        );
                }

                if (!deleted)
                {
                    return false;
                }

                SaveInternal(config);

                return true;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool>
            DeleteProxyDeviceConfigAsync(
                string id
            )
        {
            await _lock.WaitAsync();

            try
            {
                string normalizedId =
                    id?.Trim() ?? string.Empty;

                if (
                    string.IsNullOrWhiteSpace(
                        normalizedId
                    )
                )
                {
                    return false;
                }

                ConfigState config = GetInternal();

                bool deleted =
                    config.Proxy.DeviceConfigs.RemoveAll(
                        item =>
                            string.Equals(
                                item.Id,
                                normalizedId,
                                StringComparison.OrdinalIgnoreCase
                            )
                    ) > 0;

                if (!deleted)
                {
                    return false;
                }

                SaveInternal(config);

                return true;
            }
            finally
            {
                _lock.Release();
            }
        }

        private ConfigState GetInternal()
        {
            using SQLiteConnection connection =
                SqliteProcess.GetAppConnection();

            connection.Open();

            EnsureTableInternal(connection);

            const string sql = @"
                SELECT config_json
                FROM config
                WHERE config_type = @config_type
                ORDER BY updated_at DESC
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new SQLiteCommand(
                    sql,
                    connection
                );

            command.Parameters.AddWithValue(
                "@config_type",
                ConfigType
            );

            object? result =
                command.ExecuteScalar();

            if (
                result == null ||
                result == DBNull.Value
            )
            {
                return CreateEmptyConfig();
            }

            string configJson =
                result.ToString()
                ?? string.Empty;

            if (
                string.IsNullOrWhiteSpace(
                    configJson
                ) ||
                configJson.Trim() == "{}"
            )
            {
                return CreateEmptyConfig();
            }

            try
            {
                ConfigState? config =
                    JsonSerializer.Deserialize<ConfigState>(
                        configJson,
                        _jsonOptions
                    );

                return NormalizeState(config);
            }
            catch (JsonException)
            {
                return CreateEmptyConfig();
            }
        }

        private void SaveInternal(
            ConfigState config
        )
        {
            using SQLiteConnection connection =
                SqliteProcess.GetAppConnection();

            connection.Open();

            EnsureTableInternal(connection);

            using SQLiteTransaction transaction =
                connection.BeginTransaction();

            try
            {
                string configJson =
                    JsonSerializer.Serialize(
                        config,
                        _jsonOptions
                    );

                string now =
                    DateTime.UtcNow.ToString("O");

                string? existingConfigId =
                    GetConfigIdInternal(
                        connection,
                        transaction
                    );

                if (
                    string.IsNullOrWhiteSpace(
                        existingConfigId
                    )
                )
                {
                    InsertConfigInternal(
                        connection,
                        transaction,
                        configJson,
                        now
                    );
                }
                else
                {
                    UpdateConfigInternal(
                        connection,
                        transaction,
                        existingConfigId,
                        configJson,
                        now
                    );
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static string?
            GetConfigIdInternal(
                SQLiteConnection connection,
                SQLiteTransaction transaction
            )
        {
            const string sql = @"
                SELECT id
                FROM config
                WHERE config_type = @config_type
                ORDER BY updated_at DESC
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new SQLiteCommand(
                    sql,
                    connection,
                    transaction
                );

            command.Parameters.AddWithValue(
                "@config_type",
                ConfigType
            );

            object? result =
                command.ExecuteScalar();

            if (
                result == null ||
                result == DBNull.Value
            )
            {
                return null;
            }

            string id =
                result.ToString()
                ?? string.Empty;

            return string.IsNullOrWhiteSpace(id)
                ? null
                : id.Trim();
        }

        private static void InsertConfigInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string configJson,
            string createdAt
        )
        {
            string id =
                Guid.NewGuid().ToString("N");

            const string sql = @"
                INSERT INTO config (
                    id,
                    config_type,
                    config_json,
                    created_at,
                    updated_at
                )
                VALUES (
                    @id,
                    @config_type,
                    @config_json,
                    @created_at,
                    @updated_at
                );
            ";

            using SQLiteCommand command =
                new SQLiteCommand(
                    sql,
                    connection,
                    transaction
                );

            command.Parameters.AddWithValue(
                "@id",
                id
            );

            command.Parameters.AddWithValue(
                "@config_type",
                ConfigType
            );

            command.Parameters.AddWithValue(
                "@config_json",
                configJson
            );

            command.Parameters.AddWithValue(
                "@created_at",
                createdAt
            );

            command.Parameters.AddWithValue(
                "@updated_at",
                createdAt
            );

            command.ExecuteNonQuery();
        }

        private static void UpdateConfigInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string id,
            string configJson,
            string updatedAt
        )
        {
            const string sql = @"
                UPDATE config
                SET
                    config_json = @config_json,
                    updated_at = @updated_at
                WHERE id = @id
                  AND config_type = @config_type;
            ";

            using SQLiteCommand command =
                new SQLiteCommand(
                    sql,
                    connection,
                    transaction
                );

            command.Parameters.AddWithValue(
                "@id",
                id
            );

            command.Parameters.AddWithValue(
                "@config_type",
                ConfigType
            );

            command.Parameters.AddWithValue(
                "@config_json",
                configJson
            );

            command.Parameters.AddWithValue(
                "@updated_at",
                updatedAt
            );

            command.ExecuteNonQuery();
        }

        private static void EnsureTableInternal(
            SQLiteConnection connection
        )
        {
            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS config (
                    id TEXT NOT NULL PRIMARY KEY,
                    config_type TEXT NOT NULL,
                    config_json TEXT NOT NULL DEFAULT '{}',
                    created_at TEXT NOT NULL,
                    updated_at TEXT NOT NULL
                );
            ";

            using (
                SQLiteCommand createTableCommand =
                    new SQLiteCommand(
                        createTableSql,
                        connection
                    )
            )
            {
                createTableCommand.ExecuteNonQuery();
            }

            const string createIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    idx_config_config_type
                ON config(config_type);
            ";

            using SQLiteCommand createIndexCommand =
                new SQLiteCommand(
                    createIndexSql,
                    connection
                );

            createIndexCommand.ExecuteNonQuery();
        }

        private static void UpsertProvider<T>(
            List<T> providers,
            T request
        )
            where T : BaseProvider
        {
            int existedIndex =
                providers.FindIndex(
                    provider =>
                        string.Equals(
                            provider.Id,
                            request.Id,
                            StringComparison.OrdinalIgnoreCase
                        )
                );

            if (existedIndex >= 0)
            {
                providers[existedIndex] =
                    request;
            }
            else
            {
                providers.Add(request);
            }
        }

        private static ConfigState CreateEmptyConfig()
        {
            return new ConfigState
            {
                Proxy = new ProxySettings
                {
                    Providers =
                        new List<ProxyProvider>(),

                    DeviceConfigs =
                        new List<ProxyDeviceConfig>()
                },

                Gmail = new GmailSettings
                {
                    Providers =
                        new List<GmailProvider>()
                },

                Phone = new PhoneSettings
                {
                    Providers =
                        new List<PhoneProvider>()
                }
            };
        }

        private static ConfigState NormalizeState(
            ConfigState? config
        )
        {
            config ??= CreateEmptyConfig();

            config.Proxy ??=
                new ProxySettings();

            config.Gmail ??=
                new GmailSettings();

            config.Phone ??=
                new PhoneSettings();

            config.Proxy.Providers ??=
                new List<ProxyProvider>();

            config.Proxy.DeviceConfigs ??=
                new List<ProxyDeviceConfig>();

            config.Gmail.Providers ??=
                new List<GmailProvider>();

            config.Phone.Providers ??=
                new List<PhoneProvider>();

            SortProviders(config);

            return config;
        }

        private static void NormalizeConfig(
            ConfigState config
        )
        {
            foreach (
                ProxyProvider provider
                in config.Proxy.Providers
            )
            {
                NormalizeProxyProvider(provider);
            }

            foreach (
                GmailProvider provider
                in config.Gmail.Providers
            )
            {
                NormalizeGmailProvider(provider);
            }

            foreach (
                PhoneProvider provider
                in config.Phone.Providers
            )
            {
                NormalizePhoneProvider(provider);
            }

            foreach (
                ProxyDeviceConfig deviceConfig
                in config.Proxy.DeviceConfigs
            )
            {
                NormalizeProxyDeviceConfig(
                    deviceConfig
                );
            }
        }

        private static void NormalizeBaseProvider(
            BaseProvider provider
        )
        {
            provider.Id =
                NormalizeId(provider.Id);

            provider.Name =
                provider.Name?.Trim()
                ?? string.Empty;

            provider.ApiKey =
                provider.ApiKey?.Trim()
                ?? string.Empty;
        }

        private static void NormalizeProxyProvider(
            ProxyProvider provider
        )
        {
            NormalizeBaseProvider(provider);

            provider.GetProxyUrl =
                provider.GetProxyUrl?.Trim()
                ?? string.Empty;

            provider.ProxyResponsePath =
                provider.ProxyResponsePath?.Trim()
                ?? string.Empty;
        }

        private static void NormalizeGmailProvider(
            GmailProvider provider
        )
        {
            NormalizeBaseProvider(provider);

            provider.ServiceCode =
                provider.ServiceCode?.Trim()
                ?? string.Empty;

            provider.GetAccountUrl =
                provider.GetAccountUrl?.Trim()
                ?? string.Empty;

            provider.GetOtpUrl =
                provider.GetOtpUrl?.Trim()
                ?? string.Empty;

            provider.AccountResponsePath =
                provider.AccountResponsePath?.Trim()
                ?? string.Empty;

            provider.RequestIdResponsePath =
                provider.RequestIdResponsePath?.Trim()
                ?? string.Empty;

            provider.OtpResponsePath =
                provider.OtpResponsePath?.Trim()
                ?? string.Empty;
        }

        private static void NormalizePhoneProvider(
            PhoneProvider provider
        )
        {
            NormalizeBaseProvider(provider);

            provider.ServiceCode =
                provider.ServiceCode?.Trim()
                ?? string.Empty;

            provider.GetPhoneUrl =
                provider.GetPhoneUrl?.Trim()
                ?? string.Empty;

            provider.GetOtpUrl =
                provider.GetOtpUrl?.Trim()
                ?? string.Empty;

            provider.PhoneResponsePath =
                provider.PhoneResponsePath?.Trim()
                ?? string.Empty;

            provider.RequestIdResponsePath =
                provider.RequestIdResponsePath?.Trim()
                ?? string.Empty;

            provider.OtpResponsePath =
                provider.OtpResponsePath?.Trim()
                ?? string.Empty;
        }

        private static void NormalizeProxyDeviceConfig(
            ProxyDeviceConfig config
        )
        {
            config.Id =
                NormalizeId(config.Id);

            config.DeviceId =
                config.DeviceId?.Trim()
                ?? string.Empty;

            config.ProviderId =
                config.ProviderId?.Trim()
                ?? string.Empty;

            config.Proxy =
                config.Proxy?.Trim()
                ?? string.Empty;

            config.Note =
                config.Note?.Trim();
        }

        private static void ValidateConfig(
            ConfigState config
        )
        {
            ValidateDuplicateProviderIds(
                config.Proxy.Providers,
                "Proxy Provider"
            );

            ValidateDuplicateProviderIds(
                config.Gmail.Providers,
                "Gmail Provider"
            );

            ValidateDuplicateProviderIds(
                config.Phone.Providers,
                "Phone Provider"
            );

            ValidateDuplicateDeviceConfigIds(
                config.Proxy.DeviceConfigs
            );

            foreach (
                ProxyProvider provider
                in config.Proxy.Providers
            )
            {
                ValidateProxyProvider(provider);
            }

            foreach (
                GmailProvider provider
                in config.Gmail.Providers
            )
            {
                ValidateGmailProvider(provider);
            }

            foreach (
                PhoneProvider provider
                in config.Phone.Providers
            )
            {
                ValidatePhoneProvider(provider);
            }

            foreach (
                ProxyDeviceConfig deviceConfig
                in config.Proxy.DeviceConfigs
            )
            {
                ValidateProxyDeviceConfig(
                    deviceConfig
                );

                bool providerExists =
                    config.Proxy.Providers.Any(
                        provider =>
                            string.Equals(
                                provider.Id,
                                deviceConfig.ProviderId,
                                StringComparison.OrdinalIgnoreCase
                            )
                    );

                if (!providerExists)
                {
                    throw new Exception(
                        $"Proxy Provider không tồn tại: {deviceConfig.ProviderId}"
                    );
                }
            }
        }

        private static void
            ValidateDuplicateProviderIds<T>(
                List<T> providers,
                string title
            )
            where T : BaseProvider
        {
            bool duplicated =
                providers
                    .GroupBy(
                        provider =>
                            provider.Id ?? string.Empty,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .Any(
                        group =>
                            group.Count() > 1
                    );

            if (duplicated)
            {
                throw new Exception(
                    $"{title} có ID bị trùng"
                );
            }
        }

        private static void
            ValidateDuplicateDeviceConfigIds(
                List<ProxyDeviceConfig> configs
            )
        {
            bool duplicated =
                configs
                    .GroupBy(
                        config =>
                            config.Id ?? string.Empty,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .Any(
                        group =>
                            group.Count() > 1
                    );

            if (duplicated)
            {
                throw new Exception(
                    "Cấu hình Proxy theo máy có ID bị trùng"
                );
            }
        }

        private static void ValidateBaseProvider(
            BaseProvider provider
        )
        {
            if (
                string.IsNullOrWhiteSpace(
                    provider.Name
                )
            )
            {
                throw new Exception(
                    "Tên Provider không được để trống"
                );
            }

            if (provider.Priority < 0)
            {
                throw new Exception(
                    "Độ ưu tiên không được nhỏ hơn 0"
                );
            }
        }

        private static void ValidateProxyProvider(
            ProxyProvider provider
        )
        {
            ValidateBaseProvider(provider);

            if (
                string.IsNullOrWhiteSpace(
                    provider.GetProxyUrl
                )
            )
            {
                throw new Exception(
                    "URL lấy Proxy không được để trống"
                );
            }

            ValidateRetryAndDelay(
                provider.GetProxyRetryPerProvider,
                provider.GetProxyDelaySeconds,
                "lấy Proxy"
            );
        }

        private static void ValidateGmailProvider(
            GmailProvider provider
        )
        {
            ValidateBaseProvider(provider);

            if (
                string.IsNullOrWhiteSpace(
                    provider.GetAccountUrl
                )
            )
            {
                throw new Exception(
                    "URL lấy tài khoản Gmail không được để trống"
                );
            }

            if (
                string.IsNullOrWhiteSpace(
                    provider.GetOtpUrl
                )
            )
            {
                throw new Exception(
                    "URL lấy OTP Gmail không được để trống"
                );
            }

            ValidateRetryAndDelay(
                provider.GetAccountRetryPerProvider,
                provider.GetAccountDelaySeconds,
                "lấy tài khoản Gmail"
            );

            ValidateRetryAndDelay(
                provider.GetOtpRetryPerProvider,
                provider.GetOtpDelaySeconds,
                "lấy OTP Gmail"
            );
        }

        private static void ValidatePhoneProvider(
            PhoneProvider provider
        )
        {
            ValidateBaseProvider(provider);

            if (
                string.IsNullOrWhiteSpace(
                    provider.GetPhoneUrl
                )
            )
            {
                throw new Exception(
                    "URL lấy số điện thoại không được để trống"
                );
            }

            if (
                string.IsNullOrWhiteSpace(
                    provider.GetOtpUrl
                )
            )
            {
                throw new Exception(
                    "URL lấy OTP điện thoại không được để trống"
                );
            }

            ValidateRetryAndDelay(
                provider.GetPhoneRetryPerProvider,
                provider.GetPhoneDelaySeconds,
                "lấy số điện thoại"
            );

            ValidateRetryAndDelay(
                provider.GetOtpRetryPerProvider,
                provider.GetOtpDelaySeconds,
                "lấy OTP điện thoại"
            );
        }

        private static void ValidateProxyDeviceConfig(
            ProxyDeviceConfig config
        )
        {
            if (
                string.IsNullOrWhiteSpace(
                    config.DeviceId
                )
            )
            {
                throw new Exception(
                    "Thiết bị không được để trống"
                );
            }

            if (
                string.IsNullOrWhiteSpace(
                    config.ProviderId
                )
            )
            {
                throw new Exception(
                    "Proxy Provider không được để trống"
                );
            }
        }

        private static void ValidateRetryAndDelay(
            int retry,
            int delaySeconds,
            string title
        )
        {
            if (retry < 1)
            {
                throw new Exception(
                    $"Số lần thử lại {title} phải lớn hơn hoặc bằng 1"
                );
            }

            if (delaySeconds < 0)
            {
                throw new Exception(
                    $"Thời gian chờ {title} không được nhỏ hơn 0"
                );
            }
        }

        private static void SortProviders(
            ConfigState config
        )
        {
            config.Proxy.Providers =
                config.Proxy.Providers
                    .OrderBy(
                        provider =>
                            provider.Priority
                    )
                    .ThenBy(
                        provider =>
                            provider.Name
                    )
                    .ToList();

            config.Gmail.Providers =
                config.Gmail.Providers
                    .OrderBy(
                        provider =>
                            provider.Priority
                    )
                    .ThenBy(
                        provider =>
                            provider.Name
                    )
                    .ToList();

            config.Phone.Providers =
                config.Phone.Providers
                    .OrderBy(
                        provider =>
                            provider.Priority
                    )
                    .ThenBy(
                        provider =>
                            provider.Name
                    )
                    .ToList();
        }

        private static string NormalizeId(
            string? id
        )
        {
            return string.IsNullOrWhiteSpace(id)
                ? Guid.NewGuid().ToString("N")
                : id.Trim();
        }
    }
}