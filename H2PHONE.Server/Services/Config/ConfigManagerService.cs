using H2PHONE.Core.Models.Config;
using H2PHONE.Core.Services.Proxy;

using CoreConfigService =
    H2PHONE.Core.Services.Config.ConfigService;

namespace H2PHONE.Server.Services.Config
{
    public sealed class ConfigManagerService
    {
        private readonly CoreConfigService _configService;
        private readonly ProxyService _proxyService;

        public ConfigManagerService(
            CoreConfigService configService,
            ProxyService proxyService
        )
        {
            _configService = configService;
            _proxyService = proxyService;
        }

        public Task<ProviderConfig> GetConfigAsync()
        {
            return _configService.GetConfigAsync();
        }

        public Task<ProviderConfig> SaveConfigAsync(
            ProviderConfig request
        )
        {
            return _configService.SaveConfigAsync(request);
        }

        public Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            return _configService
                .SaveProxyProviderAsync(request);
        }

        public Task<GmailProvider> SaveGmailProviderAsync(
            GmailProvider request
        )
        {
            return _configService
                .SaveGmailProviderAsync(request);
        }

        public Task<PhoneProvider> SavePhoneProviderAsync(
            PhoneProvider request
        )
        {
            return _configService
                .SavePhoneProviderAsync(request);
        }

        public async Task<bool> DeleteProviderAsync(
            string configType,
            string providerId
        )
        {
            bool deleted =
                await _configService
                    .DeleteProviderAsync(
                        configType,
                        providerId
                    );

            if (
                deleted &&
                string.Equals(
                    configType,
                    "proxy",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                await _proxyService
                    .DeleteByProviderIdAsync(
                        providerId
                    );
            }

            return deleted;
        }

        public Task<List<ProxyProvider>>
            GetEnabledProxyProvidersAsync()
        {
            return _configService
                .GetEnabledProxyProvidersAsync();
        }

        public Task<List<GmailProvider>>
            GetEnabledGmailProvidersAsync()
        {
            return _configService
                .GetEnabledGmailProvidersAsync();
        }

        public Task<List<PhoneProvider>>
            GetEnabledPhoneProvidersAsync()
        {
            return _configService
                .GetEnabledPhoneProvidersAsync();
        }

        public Task<ProxyProvider?>
            GetProxyProviderByIdAsync(
                string providerId
            )
        {
            return _configService
                .GetProxyProviderByIdAsync(
                    providerId
                );
        }

        public Task<GmailProvider?>
            GetGmailProviderByIdAsync(
                string providerId
            )
        {
            return _configService
                .GetGmailProviderByIdAsync(
                    providerId
                );
        }

        public Task<PhoneProvider?>
            GetPhoneProviderByIdAsync(
                string providerId
            )
        {
            return _configService
                .GetPhoneProviderByIdAsync(
                    providerId
                );
        }

        public Task<ProxyProvider?>
            GetFirstProxyProviderAsync()
        {
            return _configService
                .GetFirstProxyProviderAsync();
        }

        public Task<GmailProvider?>
            GetFirstGmailProviderAsync()
        {
            return _configService
                .GetFirstGmailProviderAsync();
        }

        public Task<PhoneProvider?>
            GetFirstPhoneProviderAsync()
        {
            return _configService
                .GetFirstPhoneProviderAsync();
        }

        public Task<ProxyProvider?>
            GetNextProxyProviderAsync(
                string currentProviderId
            )
        {
            return _configService
                .GetNextProxyProviderAsync(
                    currentProviderId
                );
        }
    }
}