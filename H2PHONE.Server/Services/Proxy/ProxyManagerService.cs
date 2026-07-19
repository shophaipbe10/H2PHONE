using H2PHONE.Core.Models.Proxy;
using H2PHONE.Core.Requests.Proxy;

using CoreProxyService =
    H2PHONE.Core.Services.Proxy.ProxyService;

namespace H2PHONE.Server.Services.Proxy
{
    public sealed class ProxyManagerService
    {
        private readonly CoreProxyService _proxyService;

        public ProxyManagerService(
            CoreProxyService proxyService
        )
        {
            _proxyService = proxyService;
        }

        public Task<List<ProxyDeviceConfig>> GetAllAsync()
        {
            return _proxyService.GetAllAsync();
        }

        public Task<ProxyDeviceConfig> SaveAsync(
            SaveProxyDeviceConfigRequest request
        )
        {
            return _proxyService.SaveAsync(request);
        }

        public Task<bool> DeleteAsync(
            string id
        )
        {
            return _proxyService.DeleteAsync(id);
        }
    }
}
