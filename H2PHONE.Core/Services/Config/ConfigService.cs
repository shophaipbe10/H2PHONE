using H2PHONE.Core.Models.Config;

namespace H2PHONE.Core.Services.Config
{
    public sealed class ConfigService
    {
        private readonly ConfigSqliteService _configSqliteService;

        public ConfigService(
            ConfigSqliteService configSqliteService
        )
        {
            _configSqliteService = configSqliteService;
        }

        public Task<ProviderConfig> GetConfigAsync()
        {
            return _configSqliteService.GetAsync();
        }

        public Task<ProviderConfig> SaveConfigAsync(
            ProviderConfig request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            request.Proxy ??= new ProxySettings();
            request.Gmail ??= new GmailSettings();
            request.Phone ??= new PhoneSettings();
            request.LinkConfigs ??= new List<LinkSetConfig>();
            request.ScheduleConfigs ??= new List<ScheduleConfig>();

            request.Proxy.Providers ??=
                new List<ProxyProvider>();

            request.Gmail.Providers ??=
                new List<GmailProvider>();

            request.Phone.Providers ??=
                new List<PhoneProvider>();

            return _configSqliteService
                .SaveAllAsync(request);
        }

        public Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return _configSqliteService
                .SaveProxyProviderAsync(request);
        }

        public Task<GmailProvider> SaveGmailProviderAsync(
            GmailProvider request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return _configSqliteService
                .SaveGmailProviderAsync(request);
        }

        public Task<PhoneProvider> SavePhoneProviderAsync(
            PhoneProvider request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return _configSqliteService
                .SavePhoneProviderAsync(request);
        }

        public Task<bool> DeleteProviderAsync(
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

            return _configSqliteService
                .DeleteProviderAsync(
                    configType.Trim(),
                    providerId.Trim()
                );
        }

        public async Task<List<ProxyProvider>>
            GetEnabledProxyProvidersAsync()
        {
            ProviderConfig config =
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
            ProviderConfig config =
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
            ProviderConfig config =
                await _configSqliteService.GetAsync();

            return config.Phone.Providers
                .Where(item => item.Enabled)
                .OrderBy(item => item.Priority)
                .ThenBy(item => item.Name)
                .ToList();
        }

        public async Task<ProxyProvider?>
            GetProxyProviderByIdAsync(
                string providerId
            )
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return null;
            }

            ProviderConfig config =
                await _configSqliteService.GetAsync();

            return config.Proxy.Providers
                .FirstOrDefault(
                    item =>
                        string.Equals(
                            item.Id,
                            providerId.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        )
                );
        }

        public async Task<GmailProvider?>
            GetGmailProviderByIdAsync(
                string providerId
            )
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return null;
            }

            ProviderConfig config =
                await _configSqliteService.GetAsync();

            return config.Gmail.Providers
                .FirstOrDefault(
                    item =>
                        string.Equals(
                            item.Id,
                            providerId.Trim(),
                            StringComparison.OrdinalIgnoreCase
                        )
                );
        }

        public async Task<PhoneProvider?>
            GetPhoneProviderByIdAsync(
                string providerId
            )
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return null;
            }

            ProviderConfig config =
                await _configSqliteService.GetAsync();

            return config.Phone.Providers
                .FirstOrDefault(
                    item =>
                        string.Equals(
                            item.Id,
                            providerId.Trim(),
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

            int currentIndex =
                providers.FindIndex(
                    item =>
                        string.Equals(
                            item.Id,
                            currentProviderId,
                            StringComparison.OrdinalIgnoreCase
                        )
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

            int nextIndex =
                currentIndex + 1;

            return nextIndex < providers.Count
                ? providers[nextIndex]
                : null;
        }
    }
}
