using PhoneFarm.Core.Models.Config;
using CoreConfigService = PhoneFarm.Core.Services.Config.ConfigService;

namespace PhoneFarm.Server.Services.Config
{
    public class ConfigManagerService
    {
        private readonly CoreConfigService _configService;

        public ConfigManagerService(
            CoreConfigService configService
        )
        {
            _configService = configService;
        }

        public Task<ConfigState> GetConfigAsync()
        {
            return _configService.GetConfigAsync();
        }

        public Task<ConfigState> SaveConfigAsync(
            ConfigState request
        )
        {
            return _configService.SaveConfigAsync(request);
        }

        public Task<ProxyProvider> SaveProxyProviderAsync(
            ProxyProvider request
        )
        {
            return _configService.SaveProxyProviderAsync(request);
        }

        public Task<GmailProvider> SaveGmailProviderAsync(
            GmailProvider request
        )
        {
            return _configService.SaveGmailProviderAsync(request);
        }

        public Task<PhoneProvider> SavePhoneProviderAsync(
            PhoneProvider request
        )
        {
            return _configService.SavePhoneProviderAsync(request);
        }

        public Task<ProxyDeviceConfig> SaveProxyDeviceConfigAsync(
            ProxyDeviceConfig request
        )
        {
            return _configService.SaveProxyDeviceConfigAsync(request);
        }

        public Task<bool> DeleteProviderAsync(
            string configType,
            string providerId
        )
        {
            return _configService.DeleteProviderAsync(
                configType,
                providerId
            );
        }

        public Task<bool> DeleteProxyDeviceConfigAsync(
            string id
        )
        {
            return _configService.DeleteProxyDeviceConfigAsync(id);
        }

        public Task<List<ProxyProvider>>
            GetEnabledProxyProvidersAsync()
        {
            return _configService.GetEnabledProxyProvidersAsync();
        }

        public Task<List<GmailProvider>>
            GetEnabledGmailProvidersAsync()
        {
            return _configService.GetEnabledGmailProvidersAsync();
        }

        public Task<List<PhoneProvider>>
            GetEnabledPhoneProvidersAsync()
        {
            return _configService.GetEnabledPhoneProvidersAsync();
        }

        public Task<ProxyProvider?>
            GetProxyProviderByIdAsync(string providerId)
        {
            return _configService
                .GetProxyProviderByIdAsync(providerId);
        }

        public Task<GmailProvider?>
            GetGmailProviderByIdAsync(string providerId)
        {
            return _configService
                .GetGmailProviderByIdAsync(providerId);
        }

        public Task<PhoneProvider?>
            GetPhoneProviderByIdAsync(string providerId)
        {
            return _configService
                .GetPhoneProviderByIdAsync(providerId);
        }

        public Task<ProxyDeviceConfig?>
            GetProxyDeviceConfigAsync(string deviceId)
        {
            return _configService
                .GetProxyDeviceConfigAsync(deviceId);
        }

        public Task<ProxyProvider?>
            GetFirstProxyProviderAsync()
        {
            return _configService.GetFirstProxyProviderAsync();
        }

        public Task<GmailProvider?>
            GetFirstGmailProviderAsync()
        {
            return _configService.GetFirstGmailProviderAsync();
        }

        public Task<PhoneProvider?>
            GetFirstPhoneProviderAsync()
        {
            return _configService.GetFirstPhoneProviderAsync();
        }

        public Task<ProxyProvider?>
            GetNextProxyProviderAsync(
                string currentProviderId
            )
        {
            return _configService.GetNextProxyProviderAsync(
                currentProviderId
            );
        }
    }
}