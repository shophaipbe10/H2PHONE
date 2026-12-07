using H2.Server.Android.Database;
using H2.Server.Android.Models.ProviderConfig;
using ProviderConfigModel = H2.Server.Android.Models.ProviderConfig.ProviderConfig;
using System.Data.SQLite;
using System.Text.Json;

namespace H2.Server.Android.Services.ProviderConfig
{
    public sealed class ProviderConfigSqliteService
    {
        private const string ConfigType = "provider";

        private readonly SemaphoreSlim _lock = new(1, 1);

        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public async Task<ProviderConfigModel> GetProviderConfigAsync()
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

        public async Task<ProviderConfigModel> SaveProviderConfigAsync(
            ProviderConfigModel request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            await _lock.WaitAsync();

            try
            {
                ProviderConfigModel config =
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
            ArgumentNullException.ThrowIfNull(request);

            await _lock.WaitAsync();

            try
            {
                NormalizeProxyProvider(request);
                ValidateProxyProvider(request);

                ProviderConfigModel config =
                    GetInternal();

                UpsertProvider(
                    config.Proxy.Providers,
                    request
                );

                ValidateProxyPortAssignments(config.Proxy.Providers);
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
            ArgumentNullException.ThrowIfNull(request);

            await _lock.WaitAsync();

            try
            {
                NormalizeGmailProvider(request);
                ValidateGmailProvider(request);

                ProviderConfigModel config =
                    GetInternal();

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
            ArgumentNullException.ThrowIfNull(request);

            await _lock.WaitAsync();

            try
            {
                NormalizePhoneProvider(request);
                ValidatePhoneProvider(request);

                ProviderConfigModel config =
                    GetInternal();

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

                ProviderConfigModel config =
                    GetInternal();

                bool deleted =
                    normalizedType switch
                    {
                        "proxy" =>
                            config.Proxy.Providers.RemoveAll(
                                provider =>
                                    string.Equals(
                                        provider.Id,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            ) > 0,

                        "gmail" =>
                            config.Gmail.Providers.RemoveAll(
                                provider =>
                                    string.Equals(
                                        provider.Id,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            ) > 0,

                        "phone" =>
                            config.Phone.Providers.RemoveAll(
                                provider =>
                                    string.Equals(
                                        provider.Id,
                                        normalizedProviderId,
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            ) > 0,

                        _ => throw new Exception(
                            $"Loại cấu hình không hợp lệ: {configType}"
                        )
                    };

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

        private ProviderConfigModel GetInternal()
        {
            using SQLiteConnection connection =
                SqliteProcess.GetH2PHONEDBConnection();

            connection.Open();

            EnsureTableInternal(connection);

            const string sql = @"
                SELECT config_json
                FROM provider_config
                WHERE config_type = @config_type
                ORDER BY updated_at DESC
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new(sql, connection);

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
                ProviderConfigModel? config =
                    JsonSerializer.Deserialize<ProviderConfigModel>(
                        configJson,
                        _jsonOptions
                    );

                if (config != null)
                    MigrateLegacyGmailSwitchThreshold(configJson, config);

                return NormalizeState(config);
            }
            catch (JsonException)
            {
                return CreateEmptyConfig();
            }
        }

        private static void MigrateLegacyGmailSwitchThreshold(
            string configJson,
            ProviderConfigModel config)
        {
            using JsonDocument document = JsonDocument.Parse(configJson);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("gmail", out JsonElement gmail) ||
                gmail.ValueKind != JsonValueKind.Object ||
                !gmail.TryGetProperty("providers", out JsonElement providers) ||
                providers.ValueKind != JsonValueKind.Array ||
                config.Gmail?.Providers == null)
                return;

            int count = Math.Min(providers.GetArrayLength(), config.Gmail.Providers.Count);
            for (int index = 0; index < count; index++)
            {
                JsonElement savedProvider = providers[index];
                if (savedProvider.ValueKind != JsonValueKind.Object ||
                    savedProvider.TryGetProperty("failedCallsBeforeSwitch", out _) ||
                    !savedProvider.TryGetProperty("getOtpFailedCyclesBeforeSwitch", out JsonElement legacyValue) ||
                    legacyValue.ValueKind != JsonValueKind.Number ||
                    !legacyValue.TryGetInt32(out int threshold))
                    continue;

                config.Gmail.Providers[index].FailedCallsBeforeSwitch = threshold;
            }
        }

        private void SaveInternal(
            ProviderConfigModel config
        )
        {
            using SQLiteConnection connection =
                SqliteProcess.GetH2PHONEDBConnection();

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
                FROM provider_config
                WHERE config_type = @config_type
                ORDER BY updated_at DESC
                LIMIT 1;
            ";

            using SQLiteCommand command =
                new(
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

            string id =
                result?.ToString()
                ?? string.Empty;

            return string.IsNullOrWhiteSpace(id)
                ? null
                : id.Trim();
        }

        private static void InsertConfigInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string configJson,
            string now
        )
        {
            const string sql = @"
                INSERT INTO provider_config (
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
                new(
                    sql,
                    connection,
                    transaction
                );

            command.Parameters.AddWithValue(
                "@id",
                Guid.NewGuid().ToString("N")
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
                now
            );

            command.Parameters.AddWithValue(
                "@updated_at",
                now
            );

            command.ExecuteNonQuery();
        }

        private static void UpdateConfigInternal(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string id,
            string configJson,
            string now
        )
        {
            const string sql = @"
                UPDATE provider_config
                SET
                    config_json = @config_json,
                    updated_at = @updated_at
                WHERE id = @id
                  AND config_type = @config_type;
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
                now
            );

            command.ExecuteNonQuery();
        }

        private static void EnsureTableInternal(
            SQLiteConnection connection
        )
        {
            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS provider_config (
                    id TEXT NOT NULL PRIMARY KEY,
                    config_type TEXT NOT NULL,
                    config_json TEXT NOT NULL DEFAULT '{}',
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

            const string createIndexSql = @"
                CREATE INDEX IF NOT EXISTS
                    ix_provider_config_config_type
                ON provider_config(config_type);
            ";

            using SQLiteCommand createIndexCommand =
                new(
                    createIndexSql,
                    connection
                );

            createIndexCommand.ExecuteNonQuery();
        }

        private static void UpsertProvider<TProvider>(
            List<TProvider> providers,
            TProvider request
        )
            where TProvider : BaseProvider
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

        private static ProviderConfigModel CreateEmptyConfig()
        {
            return new ProviderConfigModel();
        }

        private static ProviderConfigModel NormalizeState(
            ProviderConfigModel? config
        )
        {
            config ??= CreateEmptyConfig();

            config.Proxy ??= new ProviderSettings<ProxyProvider>();
            config.Gmail ??= new ProviderSettings<GmailProvider>();
            config.Phone ??= new ProviderSettings<PhoneProvider>();
            config.Modem ??= new ModemSettings();
            config.IpLookup ??= new IpLookupSettings();
            config.IpLookup.Providers ??= new List<IpLookupProvider>
            {
                new()
                {
                    Url = config.IpLookup.Url,
                    Method = config.IpLookup.Method,
                    BearerToken = config.IpLookup.BearerToken,
                    Headers = config.IpLookup.Headers,
                    Body = config.IpLookup.Body,
                    IspPath = config.IpLookup.IspPath,
                    ProvincePath = config.IpLookup.ProvincePath,
                    LocationPaths = config.IpLookup.LocationPaths,
                    LocationSeparator = config.IpLookup.LocationSeparator
                }
            };
            bool activeIpLookupProviderFound = false;
            foreach (IpLookupProvider provider in config.IpLookup.Providers.OrderBy(item => item.Priority))
            {
                static string NormalizeHostTemplate(string value) => System.Text.RegularExpressions.Regex.Replace(
                    value, @"(?<!\{)\{(?:ip|host)\}(?!\})", "{{host}}",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                provider.Url = NormalizeHostTemplate(provider.Url ?? string.Empty);
                provider.Body = NormalizeHostTemplate(provider.Body ?? string.Empty);
                provider.BearerToken = NormalizeHostTemplate(provider.BearerToken ?? string.Empty);
                provider.Headers = NormalizeHostTemplate(provider.Headers ?? string.Empty);
                provider.IspPath = NormalizeHostTemplate(provider.IspPath ?? string.Empty);
                provider.ProvincePath = NormalizeHostTemplate(provider.ProvincePath ?? string.Empty);
                provider.LocationPaths = NormalizeHostTemplate(provider.LocationPaths ?? string.Empty);
                if (!provider.Enabled) continue;
                if (activeIpLookupProviderFound) provider.Enabled = false;
                else activeIpLookupProviderFound = true;
            }
            config.Fallbacks ??= new List<FallbackItem>();
            config.CodeConfigs ??= new List<CodeSetConfig>();
            if (
                config.CodeConfigs.Count == 0 &&
                config.LegacyCodeConfigs?.Count > 0
            )
            {
                config.CodeConfigs = config.LegacyCodeConfigs;
            }
            config.LegacyCodeConfigs = null;

            foreach (CodeSetConfig codeConfig in config.CodeConfigs)
            {
                codeConfig.Codes ??= new List<CodeSetItem>();
                if (
                    codeConfig.Codes.Count == 0 &&
                    codeConfig.LegacyCodes?.Count > 0
                )
                {
                    codeConfig.Codes = codeConfig.LegacyCodes;
                }
                codeConfig.LegacyCodes = null;
                foreach (CodeSetItem code in codeConfig.Codes)
                {
                    code.Quota = Math.Max(1, code.Quota);
                    code.QuotaMin ??= code.Quota;
                    code.QuotaMax ??= code.Quota;
                }
            }
            config.ScheduleConfigs ??= new List<ScheduleConfig>();

            config.Proxy.Providers ??=
                new List<ProxyProvider>();

            config.Gmail.Providers ??=
                new List<GmailProvider>();

            config.Phone.Providers ??=
                new List<PhoneProvider>();

            SortProviders(config);

            for (int index = 0; index < config.Proxy.Providers.Count; index++)
                if (config.Proxy.Providers[index].ProxyBasePort == 0)
                    config.Proxy.Providers[index].ProxyBasePort = 30000 + index * 100;

            return config;
        }

        private static void NormalizeConfig(
            ProviderConfigModel config
        )
        {
            foreach (FallbackItem code in config.Fallbacks)
            {
                code.Id = NormalizeId(code.Id);
                code.Variable = code.Variable?.Trim() ?? string.Empty;
                code.Value = code.Value?.Trim() ?? string.Empty;
            }
            foreach (CodeSetConfig codeConfig in config.CodeConfigs)
            {
                codeConfig.Id = NormalizeId(codeConfig.Id);
                codeConfig.Name = codeConfig.Name?.Trim() ?? string.Empty;
                codeConfig.Codes ??= new List<CodeSetItem>();
                if (
                    codeConfig.Codes.Count == 0 &&
                    codeConfig.LegacyCodes?.Count > 0
                )
                {
                    codeConfig.Codes = codeConfig.LegacyCodes;
                }
                codeConfig.LegacyCodes = null;
                foreach (CodeSetItem code in codeConfig.Codes)
                {
                    code.Value = code.Value?.Trim() ?? string.Empty;
                    code.Tag = code.Tag?.Trim() ?? string.Empty;
                    code.Quota = Math.Max(1, code.Quota);
                    code.QuotaMin = Math.Max(1, code.QuotaMin ?? code.Quota);
                    code.QuotaMax = Math.Max(code.QuotaMin.Value, code.QuotaMax ?? code.Quota);
                }
            }

            foreach (ScheduleConfig schedule in config.ScheduleConfigs)
            {
                schedule.Id = NormalizeId(schedule.Id);
                schedule.Name = schedule.Name?.Trim() ?? string.Empty;
                schedule.CycleLength = Math.Max(1, schedule.CycleLength);
                schedule.Groups ??= new List<ScheduleGroup>();
                foreach (ScheduleGroup group in schedule.Groups)
                {
                    group.Id = NormalizeId(group.Id);
                    group.Name = group.Name?.Trim() ?? string.Empty;
                    group.Positions = group.Positions?.Trim() ?? string.Empty;
                }
            }

            for (int index = 0; index < config.Proxy.Providers.Count; index++)
            {
                ProxyProvider provider = config.Proxy.Providers[index];
                if (provider.ProxyBasePort == 0)
                    provider.ProxyBasePort = 30000 + index * 100;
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

            provider.BaseUrl =
                provider.BaseUrl?.Trim().TrimEnd('/')
                ?? string.Empty;

            provider.GetBalanceMethod =
                NormalizeHttpMethod(provider.GetBalanceMethod);

            provider.GetBalanceUrl =
                provider.GetBalanceUrl?.Trim()
                ?? string.Empty;

            provider.GetBalanceBearerToken =
                provider.GetBalanceBearerToken?.Trim()
                ?? string.Empty;

            provider.GetBalanceHeaders =
                provider.GetBalanceHeaders?.Trim()
                ?? string.Empty;

            provider.GetBalanceBody =
                provider.GetBalanceBody?.Trim()
                ?? string.Empty;

            provider.BalanceResponsePath =
                provider.BalanceResponsePath?.Trim()
                ?? string.Empty;

            provider.BalanceCurrency =
                string.IsNullOrWhiteSpace(provider.BalanceCurrency)
                    ? "VND"
                    : provider.BalanceCurrency.Trim().ToUpperInvariant();

        }

        private static void NormalizeProxyProvider(
            ProxyProvider provider
        )
        {
            NormalizeBaseProvider(provider);

            provider.ApiKeys ??=
                new List<ProviderApiKey>();

            foreach (ProviderApiKey apiKey in provider.ApiKeys)
            {
                apiKey.Id = NormalizeId(apiKey.Id);
                apiKey.Name = apiKey.Name?.Trim() ?? string.Empty;
                apiKey.ApiKey = apiKey.ApiKey?.Trim() ?? string.Empty;
                apiKey.DeviceId = apiKey.DeviceId?.Trim() ?? string.Empty;
            }

            provider.GetProxyUrl =
                provider.GetProxyUrl?.Trim()
                ?? string.Empty;

            provider.GetProxyMethod = NormalizeHttpMethod(provider.GetProxyMethod);
            provider.GetProxyBearerToken = provider.GetProxyBearerToken?.Trim() ?? string.Empty;
            provider.GetProxyHeaders = provider.GetProxyHeaders?.Trim() ?? string.Empty;
            provider.GetProxyBody = provider.GetProxyBody?.Trim() ?? string.Empty;

            provider.ProxyResponsePath =
                provider.ProxyResponsePath?.Trim()
                ?? string.Empty;
            provider.ProxyFormat = string.IsNullOrWhiteSpace(provider.ProxyFormat)
                ? "host:port:username:password" : provider.ProxyFormat.Trim();
            provider.ProxyCustomFormat = provider.ProxyCustomFormat?.Trim() ?? string.Empty;
            provider.ProxyUsername = provider.ProxyUsername?.Trim() ?? string.Empty;
            provider.ProxyPassword ??= string.Empty;
            if (provider.ProxyBasePort == 0) provider.ProxyBasePort = 30000;
        }

        private static void NormalizeGmailProvider(
            GmailProvider provider
        )
        {
            NormalizeBaseProvider(provider);

            provider.ApiKey =
                string.IsNullOrWhiteSpace(provider.ApiKey)
                    ? provider.LegacyApiKeys?.FirstOrDefault()?.ApiKey?.Trim() ?? string.Empty
                    : provider.ApiKey.Trim();

            provider.LegacyApiKeys = null;

            provider.ServiceCode =
                provider.ServiceCode?.Trim()
                ?? string.Empty;

            provider.GetAccountUrl =
                provider.GetAccountUrl?.Trim()
                ?? string.Empty;

            provider.GetAccountMethod = NormalizeHttpMethod(provider.GetAccountMethod);
            provider.GetAccountBearerToken = provider.GetAccountBearerToken?.Trim() ?? string.Empty;
            provider.GetAccountHeaders = provider.GetAccountHeaders?.Trim() ?? string.Empty;
            provider.GetAccountBody = provider.GetAccountBody?.Trim() ?? string.Empty;

            provider.GetOtpUrl =
                provider.GetOtpUrl?.Trim()
                ?? string.Empty;

            provider.GetOtpMethod = NormalizeHttpMethod(provider.GetOtpMethod);
            provider.GetOtpBearerToken = provider.GetOtpBearerToken?.Trim() ?? string.Empty;
            provider.GetOtpHeaders = provider.GetOtpHeaders?.Trim() ?? string.Empty;
            provider.GetOtpBody = provider.GetOtpBody?.Trim() ?? string.Empty;

            provider.AccountResponsePath =
                provider.AccountResponsePath?.Trim()
                ?? string.Empty;

            provider.GetAccountRequestIdResponsePath =
                provider.GetAccountRequestIdResponsePath?.Trim()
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

            provider.ApiKey =
                string.IsNullOrWhiteSpace(provider.ApiKey)
                    ? provider.LegacyApiKeys?.FirstOrDefault()?.ApiKey?.Trim() ?? string.Empty
                    : provider.ApiKey.Trim();

            provider.LegacyApiKeys = null;

            provider.ServiceCode =
                provider.ServiceCode?.Trim()
                ?? string.Empty;

            provider.GetPhoneUrl =
                provider.GetPhoneUrl?.Trim()
                ?? string.Empty;

            provider.GetPhoneMethod = NormalizeHttpMethod(provider.GetPhoneMethod);
            provider.GetPhoneBearerToken = provider.GetPhoneBearerToken?.Trim() ?? string.Empty;
            provider.GetPhoneHeaders = provider.GetPhoneHeaders?.Trim() ?? string.Empty;
            provider.GetPhoneBody = provider.GetPhoneBody?.Trim() ?? string.Empty;

            provider.GetOtpUrl =
                provider.GetOtpUrl?.Trim()
                ?? string.Empty;

            provider.GetOtpMethod = NormalizeHttpMethod(provider.GetOtpMethod);
            provider.GetOtpBearerToken = provider.GetOtpBearerToken?.Trim() ?? string.Empty;
            provider.GetOtpHeaders = provider.GetOtpHeaders?.Trim() ?? string.Empty;
            provider.GetOtpBody = provider.GetOtpBody?.Trim() ?? string.Empty;

            provider.PhoneResponsePath =
                provider.PhoneResponsePath?.Trim()
                ?? string.Empty;

            provider.GetPhoneRequestIdResponsePath =
                provider.GetPhoneRequestIdResponsePath?.Trim()
                ?? string.Empty;

            provider.OtpResponsePath =
                provider.OtpResponsePath?.Trim()
                ?? string.Empty;
        }

        private static void ValidateConfig(
            ProviderConfigModel config
        )
        {
            ValidateWorkflowConfigs(config);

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

            foreach (
                ProxyProvider provider
                in config.Proxy.Providers
            )
            {
                ValidateProxyProvider(provider);
            }

            ValidateProxyPortAssignments(config.Proxy.Providers);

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
        }

        private static void ValidateDuplicateProviderIds<TProvider>(
            List<TProvider> providers,
            string title
        )
            where TProvider : BaseProvider
        {
            bool duplicated =
                providers
                    .GroupBy(
                        provider => provider.Id,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .Any(group => group.Count() > 1);

            if (duplicated)
            {
                throw new Exception(
                    $"{title} có ID bị trùng"
                );
            }
        }

        private static void ValidateBaseProvider(
            BaseProvider provider
        )
        {
            if (provider.SwitchProviderWhenFailed && provider.FailedCallsBeforeSwitch < 1)
                throw new Exception("Số lần lỗi để đổi Provider phải lớn hơn hoặc bằng 1");

            if (string.IsNullOrWhiteSpace(provider.Name))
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

            if (
                !string.IsNullOrWhiteSpace(provider.BaseUrl) &&
                (
                    !Uri.TryCreate(provider.BaseUrl, UriKind.Absolute, out Uri? baseUri) ||
                    (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)
                )
            )
            {
                throw new Exception(
                    $"Base URL của Provider {provider.Name} không hợp lệ"
                );
            }

            if (
                provider.BalanceEnabled &&
                string.IsNullOrWhiteSpace(provider.GetBalanceUrl)
            )
            {
                throw new Exception(
                    $"Provider {provider.Name} chưa cấu hình URL kiểm tra số dư"
                );
            }

            if (provider.BalanceEnabled)
            {
                if (provider.BalanceCurrency is not ("VND" or "USD"))
                {
                    throw new Exception(
                        $"Đơn vị tiền của Provider {provider.Name} chỉ hỗ trợ VND hoặc USD"
                    );
                }

                ValidateProviderEndpoint(
                    provider,
                    provider.GetBalanceUrl,
                    "URL kiểm tra số dư"
                );
            }

        }

        private static void ValidateWorkflowConfigs(ProviderConfigModel config)
        {
            if (config.Fallbacks.Any(item => item.Variable is not ("code" or "account" or "password" or "proxy")))
                throw new Exception("Biến Fallback không hợp lệ");
            if (config.Fallbacks.Any(item => string.IsNullOrWhiteSpace(item.Value)))
                throw new Exception("Nội dung Fallback không được để trống");
            if (config.Fallbacks.GroupBy(item => item.Variable, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                throw new Exception("Mỗi biến chỉ được có một Fallback");
            if (config.Fallbacks.GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                throw new Exception("ID Fallback bị trùng");
            if (config.CodeConfigs.GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                throw new Exception("ID bộ code bị trùng");
            if (config.ScheduleConfigs.GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                throw new Exception("ID mẫu lượt bị trùng");

            foreach (CodeSetConfig codeConfig in config.CodeConfigs)
            {
                if (string.IsNullOrWhiteSpace(codeConfig.Name)) throw new Exception("Tên bộ code không được để trống");
                if (codeConfig.Codes.Count == 0) throw new Exception($"Bộ code {codeConfig.Name} chưa có code");
                if (codeConfig.Codes.Any(item => string.IsNullOrWhiteSpace(item.Value))) throw new Exception($"Bộ code {codeConfig.Name} có giá trị code trống");
                if (codeConfig.Codes.Any(item => (item.QuotaMin ?? item.Quota) > (item.QuotaMax ?? item.Quota)))
                    throw new Exception($"Bộ code {codeConfig.Name} có quota từ lớn hơn quota đến");
                if (codeConfig.Codes.GroupBy(item => item.Value, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                    throw new Exception($"Bộ code {codeConfig.Name} có code bị trùng");
            }

            foreach (ScheduleConfig schedule in config.ScheduleConfigs)
            {
                if (string.IsNullOrWhiteSpace(schedule.Name)) throw new Exception("Tên mẫu lượt không được để trống");
                if (schedule.Groups.GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
                    throw new Exception($"Mẫu lượt {schedule.Name} có ID tên lượt bị trùng");
                foreach (ScheduleGroup group in schedule.Groups)
                {
                    if (string.IsNullOrWhiteSpace(group.Name) || string.IsNullOrWhiteSpace(group.Positions))
                        throw new Exception($"Mẫu lượt {schedule.Name} có tên lượt hoặc vị trí bị trống");
                }
            }
        }

        private static void ValidateProxyApiKeys(
            ProxyProvider provider
        )
        {
            bool duplicatedApiKeyIds =
                provider.ApiKeys
                    .GroupBy(
                        item => item.Id,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .Any(group => group.Count() > 1);

            if (duplicatedApiKeyIds)
            {
                throw new Exception(
                    $"Provider {provider.Name} có API key ID bị trùng"
                );
            }

            bool duplicatedDeviceIds = provider.ApiKeys
                .Where(item => !string.IsNullOrWhiteSpace(item.DeviceId))
                .GroupBy(item => item.DeviceId, StringComparer.OrdinalIgnoreCase)
                .Any(group => group.Count() > 1);

            if (duplicatedDeviceIds)
            {
                throw new Exception($"Provider {provider.Name} có thiết bị được gán cho nhiều API key");
            }

            foreach (
                ProviderApiKey apiKey
                in provider.ApiKeys
            )
            {
                if (string.IsNullOrWhiteSpace(apiKey.DeviceId))
                {
                    throw new Exception($"API key {apiKey.Name} của Provider {provider.Name} chưa được gán thiết bị");
                }

                if (string.IsNullOrWhiteSpace(apiKey.Name))
                {
                    throw new Exception(
                        $"Tên API key của Provider {provider.Name} không được để trống"
                    );
                }

                if (string.IsNullOrWhiteSpace(apiKey.ApiKey))
                {
                    throw new Exception(
                        $"API key {apiKey.Name} của Provider {provider.Name} không được để trống"
                    );
                }
            }
        }

        private static void ValidateProxyPortAssignments(IReadOnlyCollection<ProxyProvider> providers)
        {
            var assignedDevices = new Dictionary<int, string>();
            foreach (ProxyProvider provider in providers.Where(item => item.ProxyAuthenticationEnabled))
            {
                for (int index = 0; index < provider.ApiKeys.Count; index++)
                {
                    int port = provider.GetLocalPort(provider.ApiKeys[index]);
                    string deviceId = provider.ApiKeys[index].DeviceId;
                    if (assignedDevices.TryGetValue(port, out string? otherDeviceId) &&
                        !string.Equals(otherDeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                        throw new Exception($"Port proxy {port} đã gán cho thiết bị khác");
                    assignedDevices[port] = deviceId;
                }
            }
        }

        private static void ValidateProxyProvider(
            ProxyProvider provider
        )
        {
            ValidateBaseProvider(provider);
            ValidateProxyApiKeys(provider);
            if (provider.ProxyBandwidthLimitMbps < 0 || provider.ProxyBandwidthLimitMbps > 10000)
                throw new Exception($"Provider {provider.Name} có giới hạn Mbps không hợp lệ (0–10000)");
            if (provider.ProxyAuthenticationEnabled &&
                (provider.ProxyBasePort < 1024 ||
                 provider.ProxyBasePort > 65535 - provider.ApiKeys.Count))
                throw new Exception($"Provider {provider.Name} có dải port proxy không hợp lệ");
            if (provider.ProxyAuthenticationEnabled && provider.ProxyFormat == "configured_credentials" &&
                (string.IsNullOrWhiteSpace(provider.ProxyUsername) || string.IsNullOrEmpty(provider.ProxyPassword)))
                throw new Exception($"Provider {provider.Name} cần nhập tài khoản và mật khẩu proxy");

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

            ValidateProviderEndpoint(provider, provider.GetProxyUrl, "URL lấy Proxy");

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

            if (string.IsNullOrWhiteSpace(provider.ApiKey))
            {
                throw new Exception(
                    $"Provider {provider.Name} chưa có API key"
                );
            }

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

            ValidateProviderEndpoint(provider, provider.GetAccountUrl, "URL lấy tài khoản Gmail");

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

            ValidateProviderEndpoint(provider, provider.GetOtpUrl, "URL lấy OTP Gmail");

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

            if (string.IsNullOrWhiteSpace(provider.ApiKey))
            {
                throw new Exception(
                    $"Provider {provider.Name} chưa có API key"
                );
            }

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

            ValidateProviderEndpoint(provider, provider.GetPhoneUrl, "URL lấy số điện thoại");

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

            ValidateProviderEndpoint(provider, provider.GetOtpUrl, "URL lấy OTP điện thoại");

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

        private static void ValidateProviderEndpoint(
            BaseProvider provider,
            string endpoint,
            string title
        )
        {
            try
            {
                ProviderUrlResolver.Resolve(provider.BaseUrl, endpoint);
            }
            catch (Exception)
            {
                throw new Exception(
                    $"{title} phải là URL đầy đủ hoặc Provider {provider.Name} phải có Base URL hợp lệ"
                );
            }
        }

        private static void SortProviders(
            ProviderConfigModel config
        )
        {
            config.Proxy.Providers =
                config.Proxy.Providers
                    .OrderBy(provider => provider.Priority)
                    .ThenBy(provider => provider.Name)
                    .ToList();

            config.Gmail.Providers =
                config.Gmail.Providers
                    .OrderBy(provider => provider.Priority)
                    .ThenBy(provider => provider.Name)
                    .ToList();

            config.Phone.Providers =
                config.Phone.Providers
                    .OrderBy(provider => provider.Priority)
                    .ThenBy(provider => provider.Name)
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

        private static string NormalizeHttpMethod(string? method)
        {
            string normalized = string.IsNullOrWhiteSpace(method)
                ? "GET"
                : method.Trim().ToUpperInvariant();

            return normalized is "GET" or "POST" or "PUT" or "PATCH" or "DELETE"
                ? normalized
                : throw new Exception($"HTTP method khong hop le: {method}");
        }
    }
}
