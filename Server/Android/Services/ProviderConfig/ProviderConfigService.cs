using H2.Server.Android.Models.ProviderConfig;
using ProviderConfigModel = H2.Server.Android.Models.ProviderConfig.ProviderConfig;

namespace H2.Server.Android.Services.ProviderConfig
{
    public sealed class ProviderConfigService
    {
        private readonly ProviderConfigSqliteService _providerConfigSqliteService;

        public ProviderConfigService(
            ProviderConfigSqliteService providerConfigSqliteService
        )
        {
            _providerConfigSqliteService = providerConfigSqliteService;
        }

        public Task<ProviderConfigModel> GetProviderConfigAsync()
        {
            return _providerConfigSqliteService.GetProviderConfigAsync();
        }

        public Task<ProviderConfigModel> SaveProviderConfigAsync(
            ProviderConfigModel request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            request.Proxy ??= new ProviderSettings<ProxyProvider>();
            request.Gmail ??= new ProviderSettings<GmailProvider>();
            request.Phone ??= new ProviderSettings<PhoneProvider>();
            request.Modem ??= new ModemSettings();
            request.IpLookup ??= new IpLookupSettings();
            request.Fallbacks ??= new List<FallbackItem>();
            request.CodeConfigs ??= new List<CodeSetConfig>();
            request.ScheduleConfigs ??= new List<ScheduleConfig>();

            request.Proxy.Providers ??=
                new List<ProxyProvider>();

            request.Gmail.Providers ??=
                new List<GmailProvider>();

            request.Phone.Providers ??=
                new List<PhoneProvider>();

            return _providerConfigSqliteService
                .SaveProviderConfigAsync(request);
        }

        public Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return _providerConfigSqliteService
                .SaveProxyProviderAsync(request);
        }

        public Task<GmailProvider> SaveGmailProviderAsync(
            GmailProvider request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return _providerConfigSqliteService
                .SaveGmailProviderAsync(request);
        }

        public Task<PhoneProvider> SavePhoneProviderAsync(
            PhoneProvider request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            return _providerConfigSqliteService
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

            return _providerConfigSqliteService
                .DeleteProviderAsync(
                    configType.Trim(),
                    providerId.Trim()
                );
        }

        public async Task<List<ProxyProvider>>
            GetEnabledProxyProvidersAsync()
        {
            ProviderConfigModel config =
                await _providerConfigSqliteService.GetProviderConfigAsync();

            return config.Proxy.Providers
                .Where(item => item.Enabled)
                .OrderBy(item => item.Priority)
                .ThenBy(item => item.Name)
                .ToList();
        }

        public async Task<List<GmailProvider>>
            GetEnabledGmailProvidersAsync()
        {
            ProviderConfigModel config =
                await _providerConfigSqliteService.GetProviderConfigAsync();

            return config.Gmail.Providers
                .Where(item => item.Enabled)
                .OrderBy(item => item.Priority)
                .ThenBy(item => item.Name)
                .ToList();
        }

        public async Task<List<PhoneProvider>>
            GetEnabledPhoneProvidersAsync()
        {
            ProviderConfigModel config =
                await _providerConfigSqliteService.GetProviderConfigAsync();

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

            ProviderConfigModel config =
                await _providerConfigSqliteService.GetProviderConfigAsync();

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

            ProviderConfigModel config =
                await _providerConfigSqliteService.GetProviderConfigAsync();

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

            ProviderConfigModel config =
                await _providerConfigSqliteService.GetProviderConfigAsync();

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

            if (!currentProvider.SwitchProviderWhenFailed)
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
