using H2.Server.Android.Models.ProviderConfig;
using H2.Server.Android.Services.Proxy;
using H2.Server.Android.Services.Workflow;
using ProviderConfigModel = H2.Server.Android.Models.ProviderConfig.ProviderConfig;

namespace H2.Server.Android.Services.ProviderConfig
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
            var previous = await _providerConfigService.GetProviderConfigAsync();
            var saved = await _providerConfigService.SaveProviderConfigAsync(request);
            foreach (var provider in previous.Proxy.Providers.Where(item => item.ProxyAuthenticationEnabled))
            {
                var current = saved.Proxy.Providers.FirstOrDefault(item => item.Id == provider.Id);
                if (current is null || !current.ProxyAuthenticationEnabled)
                    await CloseProviderRelaysAsync(provider);
                else
                    AuthenticatedProxyRelay.UpdateBandwidthGroup(current.Id, current.ProxyBandwidthLimitMbps);
            }
            await _linkQuotaService.SyncNewConfiguredCodesAsync(saved.CodeConfigs);
            return saved;
        }

        public Task<List<ProviderBalance>> GetProviderBalancesAsync(
            CancellationToken cancellationToken = default
        )
        {
            return _providerBalanceService.GetBalancesAsync(cancellationToken);
        }

        public async Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            var previous = await _providerConfigService.GetProxyProviderByIdAsync(request.Id);
            var saved = await _providerConfigService.SaveProxyProviderAsync(request);
            if (previous?.ProxyAuthenticationEnabled == true && !saved.ProxyAuthenticationEnabled)
                await CloseProviderRelaysAsync(previous);
            else if (saved.ProxyAuthenticationEnabled)
                AuthenticatedProxyRelay.UpdateBandwidthGroup(saved.Id, saved.ProxyBandwidthLimitMbps);
            return saved;
        }

        private static async Task CloseProviderRelaysAsync(ProxyProvider provider)
        {
            await Task.WhenAll(provider.ApiKeys
                .Where(key => !string.IsNullOrWhiteSpace(key.DeviceId))
                .Select(key => AuthenticatedProxyRelay.DetachIfPortAsync(key.DeviceId,
                    provider.GetLocalPort(key))));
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
