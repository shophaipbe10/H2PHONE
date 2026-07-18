using PhoneFarm.Core.Models.Config;

namespace PhoneFarm.Core.Services.Config
{
    public class ConfigService
    {
        private readonly ConfigSqliteService _configSqliteService;

        public ConfigService(
            ConfigSqliteService configSqliteService
        )
        {
            _configSqliteService = configSqliteService;
        }

        public async Task<ConfigState> GetConfigAsync()
        {
            return await _configSqliteService.GetAsync();
        }

        public async Task<ConfigState> SaveConfigAsync(
            ConfigState request
        )
        {
            if (request == null)
            {
                throw new Exception(
                    "Dữ liệu cấu hình không hợp lệ"
                );
            }

            request.Proxy ??= new ProxySettings();
            request.Gmail ??= new GmailSettings();
            request.Phone ??= new PhoneSettings();

            request.Proxy.Providers ??=
                new List<ProxyProvider>();

            request.Proxy.DeviceConfigs ??=
                new List<ProxyDeviceConfig>();

            request.Gmail.Providers ??=
                new List<GmailProvider>();

            request.Phone.Providers ??=
                new List<PhoneProvider>();

            return await _configSqliteService.SaveAllAsync(
                request
            );
        }

        public async Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            if (request == null)
            {
                throw new Exception(
                    "Dữ liệu Proxy Provider không hợp lệ"
                );
            }

            NormalizeBaseProvider(request);

            request.GetProxyUrl =
                request.GetProxyUrl?.Trim() ?? string.Empty;

            request.ProxyResponsePath =
                request.ProxyResponsePath?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(request.GetProxyUrl))
            {
                throw new Exception(
                    "URL lấy Proxy không được để trống"
                );
            }

            ValidateRetryAndDelay(
                request.GetProxyRetryPerProvider,
                request.GetProxyDelaySeconds,
                "Proxy"
            );

            return await _configSqliteService
                .SaveProxyProviderAsync(request);
        }

        public async Task<GmailProvider> SaveGmailProviderAsync(
            GmailProvider request
        )
        {
            if (request == null)
            {
                throw new Exception(
                    "Dữ liệu Gmail Provider không hợp lệ"
                );
            }

            NormalizeBaseProvider(request);

            request.ServiceCode =
                request.ServiceCode?.Trim() ?? string.Empty;

            request.GetAccountUrl =
                request.GetAccountUrl?.Trim() ?? string.Empty;

            request.GetOtpUrl =
                request.GetOtpUrl?.Trim() ?? string.Empty;

            request.AccountResponsePath =
                request.AccountResponsePath?.Trim()
                ?? string.Empty;

            request.RequestIdResponsePath =
                request.RequestIdResponsePath?.Trim()
                ?? string.Empty;

            request.OtpResponsePath =
                request.OtpResponsePath?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(
                request.GetAccountUrl
            ))
            {
                throw new Exception(
                    "URL lấy tài khoản Gmail không được để trống"
                );
            }

            if (string.IsNullOrWhiteSpace(request.GetOtpUrl))
            {
                throw new Exception(
                    "URL lấy OTP Gmail không được để trống"
                );
            }

            ValidateRetryAndDelay(
                request.GetAccountRetryPerProvider,
                request.GetAccountDelaySeconds,
                "Lấy tài khoản Gmail"
            );

            ValidateRetryAndDelay(
                request.GetOtpRetryPerProvider,
                request.GetOtpDelaySeconds,
                "Lấy OTP Gmail"
            );

            return await _configSqliteService
                .SaveGmailProviderAsync(request);
        }

        public async Task<PhoneProvider> SavePhoneProviderAsync(
            PhoneProvider request
        )
        {
            if (request == null)
            {
                throw new Exception(
                    "Dữ liệu Phone Provider không hợp lệ"
                );
            }

            NormalizeBaseProvider(request);

            request.ServiceCode =
                request.ServiceCode?.Trim() ?? string.Empty;

            request.GetPhoneUrl =
                request.GetPhoneUrl?.Trim() ?? string.Empty;

            request.GetOtpUrl =
                request.GetOtpUrl?.Trim() ?? string.Empty;

            request.PhoneResponsePath =
                request.PhoneResponsePath?.Trim()
                ?? string.Empty;

            request.RequestIdResponsePath =
                request.RequestIdResponsePath?.Trim()
                ?? string.Empty;

            request.OtpResponsePath =
                request.OtpResponsePath?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(
                request.GetPhoneUrl
            ))
            {
                throw new Exception(
                    "URL lấy số điện thoại không được để trống"
                );
            }

            if (string.IsNullOrWhiteSpace(request.GetOtpUrl))
            {
                throw new Exception(
                    "URL lấy OTP điện thoại không được để trống"
                );
            }

            ValidateRetryAndDelay(
                request.GetPhoneRetryPerProvider,
                request.GetPhoneDelaySeconds,
                "Lấy số điện thoại"
            );

            ValidateRetryAndDelay(
                request.GetOtpRetryPerProvider,
                request.GetOtpDelaySeconds,
                "Lấy OTP điện thoại"
            );

            return await _configSqliteService
                .SavePhoneProviderAsync(request);
        }

        public async Task<ProxyDeviceConfig>
            SaveProxyDeviceConfigAsync(
                ProxyDeviceConfig request
            )
        {
            if (request == null)
            {
                throw new Exception(
                    "Dữ liệu cấu hình Proxy thiết bị không hợp lệ"
                );
            }

            request.DeviceId =
                request.DeviceId?.Trim() ?? string.Empty;

            request.ProviderId =
                request.ProviderId?.Trim() ?? string.Empty;

            request.Proxy =
                request.Proxy?.Trim() ?? string.Empty;

            request.Note = request.Note?.Trim();

            if (string.IsNullOrWhiteSpace(request.DeviceId))
            {
                throw new Exception(
                    "Thiết bị không được để trống"
                );
            }

            if (string.IsNullOrWhiteSpace(
                request.ProviderId
            ))
            {
                throw new Exception(
                    "Proxy Provider không được để trống"
                );
            }

            return await _configSqliteService
                .SaveProxyDeviceConfigAsync(request);
        }

        public async Task<bool> DeleteProviderAsync(
            string configType,
            string providerId
        )
        {
            if (string.IsNullOrWhiteSpace(configType))
            {
                throw new Exception(
                    "Loại cấu hình không hợp lệ"
                );
            }

            if (string.IsNullOrWhiteSpace(providerId))
            {
                throw new Exception(
                    "Provider ID không hợp lệ"
                );
            }

            return await _configSqliteService
                .DeleteProviderAsync(
                    configType.Trim(),
                    providerId.Trim()
                );
        }

        public async Task<bool> DeleteProxyDeviceConfigAsync(
            string id
        )
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new Exception(
                    "ID cấu hình Proxy không hợp lệ"
                );
            }

            return await _configSqliteService
                .DeleteProxyDeviceConfigAsync(id.Trim());
        }

        public async Task<List<ProxyProvider>>
            GetEnabledProxyProvidersAsync()
        {
            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Proxy.Providers
                .Where(item => item.Enabled)
                .OrderBy(item => item.Priority)
                .ThenBy(item => item.Name)
                .ToList();
        }

        public async Task<List<GmailProvider>>
            GetEnabledGmailProvidersAsync()
        {
            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Gmail.Providers
                .Where(item => item.Enabled)
                .OrderBy(item => item.Priority)
                .ThenBy(item => item.Name)
                .ToList();
        }

        public async Task<List<PhoneProvider>>
            GetEnabledPhoneProvidersAsync()
        {
            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Phone.Providers
                .Where(item => item.Enabled)
                .OrderBy(item => item.Priority)
                .ThenBy(item => item.Name)
                .ToList();
        }

        public async Task<ProxyProvider?>
            GetProxyProviderByIdAsync(string providerId)
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return null;
            }

            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Proxy.Providers.FirstOrDefault(
                item => item.Id == providerId.Trim()
            );
        }

        public async Task<GmailProvider?>
            GetGmailProviderByIdAsync(string providerId)
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return null;
            }

            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Gmail.Providers.FirstOrDefault(
                item => item.Id == providerId.Trim()
            );
        }

        public async Task<PhoneProvider?>
            GetPhoneProviderByIdAsync(string providerId)
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return null;
            }

            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Phone.Providers.FirstOrDefault(
                item => item.Id == providerId.Trim()
            );
        }

        public async Task<ProxyDeviceConfig?>
            GetProxyDeviceConfigAsync(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                return null;
            }

            ConfigState config =
                await _configSqliteService.GetAsync();

            return config.Proxy.DeviceConfigs.FirstOrDefault(
                item =>
                    item.Enabled &&
                    item.DeviceId.Equals(
                        deviceId.Trim(),
                        StringComparison.OrdinalIgnoreCase
                    )
            );
        }

        public async Task<ProxyProvider?>
            GetFirstProxyProviderAsync()
        {
            List<ProxyProvider> providers =
                await GetEnabledProxyProvidersAsync();

            return providers.FirstOrDefault();
        }

        public async Task<GmailProvider?>
            GetFirstGmailProviderAsync()
        {
            List<GmailProvider> providers =
                await GetEnabledGmailProvidersAsync();

            return providers.FirstOrDefault();
        }

        public async Task<PhoneProvider?>
            GetFirstPhoneProviderAsync()
        {
            List<PhoneProvider> providers =
                await GetEnabledPhoneProvidersAsync();

            return providers.FirstOrDefault();
        }

        public async Task<ProxyProvider?>
            GetNextProxyProviderAsync(
                string currentProviderId
            )
        {
            List<ProxyProvider> providers =
                await GetEnabledProxyProvidersAsync();

            if (providers.Count == 0)
            {
                return null;
            }

            int currentIndex = providers.FindIndex(
                item => item.Id == currentProviderId
            );

            if (currentIndex < 0)
            {
                return providers[0];
            }

            ProxyProvider currentProvider =
                providers[currentIndex];

            if (
                !currentProvider
                    .SwitchProviderWhenAllDevicesFailed
            )
            {
                return null;
            }

            int nextIndex = currentIndex + 1;

            if (nextIndex >= providers.Count)
            {
                return null;
            }

            return providers[nextIndex];
        }

        private static void NormalizeBaseProvider(
            BaseProvider request
        )
        {
            request.Id =
                request.Id?.Trim() ?? string.Empty;

            request.Name =
                request.Name?.Trim() ?? string.Empty;

            request.ApiKey =
                request.ApiKey?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new Exception(
                    "Tên Provider không được để trống"
                );
            }

            if (request.Priority < 0)
            {
                throw new Exception(
                    "Độ ưu tiên không được nhỏ hơn 0"
                );
            }
        }

        private static void ValidateRetryAndDelay(
            int retry,
            int delaySeconds,
            string title
        )
        {
            if (retry < 0)
            {
                throw new Exception(
                    $"Số lần thử lại {title} không được nhỏ hơn 0"
                );
            }

            if (delaySeconds < 0)
            {
                throw new Exception(
                    $"Thời gian chờ {title} không được nhỏ hơn 0"
                );
            }
        }
    }
}