using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Core.Services.WorkFlow;
using ProviderConfigModel = H2PHONE.Core.Models.ProviderConfig.ProviderConfig;

namespace H2PHONE.Core.Services.ProviderConfig
{
    public sealed class ProviderConfigManagerService
    {
        private readonly ProviderConfigService _providerConfigService;
        private readonly ProviderBalanceService _providerBalanceService;
        private readonly LinkQuotaService _linkQuotaService;

        public ProviderConfigManagerService(
            ProviderConfigService providerConfigService,
            ProviderBalanceService providerBalanceService,
            LinkQuotaService linkQuotaService
        )
        {
            _providerConfigService = providerConfigService;
            _providerBalanceService = providerBalanceService;
            _linkQuotaService = linkQuotaService;
        }

        public Task<ProviderConfigModel> GetProviderConfigAsync()
        {
            return _providerConfigService.GetProviderConfigAsync();
        }

        public async Task<ProviderConfigModel> SaveProviderConfigAsync(
            ProviderConfigModel request
        )
        {
            var saved = await _providerConfigService.SaveProviderConfigAsync(request);
            await _linkQuotaService.SyncNewConfiguredCodesAsync(saved.CodeConfigs);
            return saved;
        }

        public Task<List<ProviderBalance>> GetProviderBalancesAsync(
            CancellationToken cancellationToken = default
        )
        {
            return _providerBalanceService.GetBalancesAsync(cancellationToken);
        }

        public Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            return _providerConfigService
                .SaveProxyProviderAsync(request);
        }

        public Task<GmailProvider> SaveGmailProviderAsync(
            GmailProvider request
        )
        {
            return _providerConfigService
                .SaveGmailProviderAsync(request);
        }

        public Task<PhoneProvider> SavePhoneProviderAsync(
            PhoneProvider request
        )
        {
            return _providerConfigService
                .SavePhoneProviderAsync(request);
        }

        public async Task<bool> DeleteProviderAsync(
            string configType,
            string providerId
        )
        {
            return await _providerConfigService
                .DeleteProviderAsync(configType, providerId);
        }

        public Task<List<ProxyProvider>>
            GetEnabledProxyProvidersAsync()
        {
            return _providerConfigService
                .GetEnabledProxyProvidersAsync();
        }

        public Task<List<GmailProvider>>
            GetEnabledGmailProvidersAsync()
        {
            return _providerConfigService
                .GetEnabledGmailProvidersAsync();
        }

        public Task<List<PhoneProvider>>
            GetEnabledPhoneProvidersAsync()
        {
            return _providerConfigService
                .GetEnabledPhoneProvidersAsync();
        }

        public Task<ProxyProvider?>
            GetProxyProviderByIdAsync(
                string providerId
            )
        {
            return _providerConfigService
                .GetProxyProviderByIdAsync(
                    providerId
                );
        }

        public Task<GmailProvider?>
            GetGmailProviderByIdAsync(
                string providerId
            )
        {
            return _providerConfigService
                .GetGmailProviderByIdAsync(
                    providerId
                );
        }

        public Task<PhoneProvider?>
            GetPhoneProviderByIdAsync(
                string providerId
            )
        {
            return _providerConfigService
                .GetPhoneProviderByIdAsync(
                    providerId
                );
        }

        public Task<ProxyProvider?>
            GetFirstProxyProviderAsync()
        {
            return _providerConfigService
                .GetFirstProxyProviderAsync();
        }

        public Task<GmailProvider?>
            GetFirstGmailProviderAsync()
        {
            return _providerConfigService
                .GetFirstGmailProviderAsync();
        }

        public Task<PhoneProvider?>
            GetFirstPhoneProviderAsync()
        {
            return _providerConfigService
                .GetFirstPhoneProviderAsync();
        }

        public Task<ProxyProvider?>
            GetNextProxyProviderAsync(
                string currentProviderId
            )
        {
            return _providerConfigService
                .GetNextProxyProviderAsync(
                    currentProviderId
                );
        }
    }
}
