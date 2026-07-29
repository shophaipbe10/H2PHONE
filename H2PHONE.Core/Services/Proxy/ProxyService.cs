using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Core.Models.Proxy;
using H2PHONE.Core.Requests.Proxy;
using H2PHONE.Core.Services.ProviderConfig;

namespace H2PHONE.Core.Services.Proxy
{
    public sealed class ProxyService
    {
        private readonly ProviderConfigService _providerConfigService;
        private readonly ProxySqliteService _proxySqliteService;

        public ProxyService(
            ProviderConfigService providerConfigService,
            ProxySqliteService proxySqliteService
        )
        {
            _providerConfigService = providerConfigService;
            _proxySqliteService = proxySqliteService;
        }

        public Task<List<ProxyDeviceConfig>> GetAllAsync()
        {
            return _proxySqliteService.GetAllAsync();
        }

        public Task<ProxyDeviceConfig?> GetByDeviceIdAsync(
            string deviceId
        )
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                return Task.FromResult<
                    ProxyDeviceConfig?
                >(null);
            }

            return _proxySqliteService
                .GetByDeviceIdAsync(
                    deviceId.Trim()
                );
        }

        public async Task<ProxyDeviceConfig> SaveAsync(
            SaveProxyDeviceConfigRequest request
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            string id =
                request.Id?.Trim()
                ?? string.Empty;

            string deviceId =
                request.DeviceId?.Trim()
                ?? string.Empty;

            string providerId =
                request.ProviderId?.Trim()
                ?? string.Empty;

            string providerApiKeyId =
                request.ProviderApiKeyId?.Trim()
                ?? string.Empty;

            string proxy =
                request.Proxy?.Trim()
                ?? string.Empty;

            string? note =
                request.Note?.Trim();

            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new Exception(
                    "Device ID không được để trống"
                );
            }

            if (string.IsNullOrWhiteSpace(providerId))
            {
                throw new Exception(
                    "Proxy Provider không được để trống"
                );
            }

            if (
                string.IsNullOrWhiteSpace(
                    providerApiKeyId
                )
            )
            {
                throw new Exception(
                    "API key của Provider không được để trống"
                );
            }

            global::H2PHONE.Core.Models.ProviderConfig.ProviderConfig providerConfig =
                await _providerConfigService.GetProviderConfigAsync();

            ProxyProvider? provider =
                providerConfig.Proxy.Providers
                    .FirstOrDefault(
                        item =>
                            string.Equals(
                                item.Id,
                                providerId,
                                StringComparison.OrdinalIgnoreCase
                            )
                    );

            if (provider == null)
            {
                throw new Exception(
                    "Proxy Provider không tồn tại"
                );
            }

            ProviderApiKey? providerApiKey =
                provider.ApiKeys.FirstOrDefault(
                    item =>
                        string.Equals(
                            item.Id,
                            providerApiKeyId,
                            StringComparison.OrdinalIgnoreCase
                        )
                );

            if (providerApiKey == null)
            {
                throw new Exception(
                    "API key không thuộc Proxy Provider đã chọn"
                );
            }

            ProxyDeviceConfig? existedByDevice =
                await _proxySqliteService
                    .GetByDeviceIdAsync(deviceId);

            if (
                existedByDevice != null &&
                !string.Equals(
                    existedByDevice.Id,
                    id,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                throw new Exception(
                    $"Thiết bị {deviceId} đã có cấu hình Proxy"
                );
            }

            ProxyDeviceConfig model = new()
            {
                Id =
                    string.IsNullOrWhiteSpace(id)
                        ? Guid.NewGuid().ToString("N")
                        : id,

                DeviceId =
                    deviceId,

                ProviderId =
                    providerId,

                ProviderApiKeyId =
                    providerApiKeyId,

                Proxy =
                    proxy,

                Note =
                    string.IsNullOrWhiteSpace(note)
                        ? null
                        : note,

                Enabled =
                    request.Enabled
            };

            return await _proxySqliteService
                .SaveAsync(model);
        }

        public async Task<bool> DeleteAsync(
            string id
        )
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new Exception(
                    "ID cấu hình Proxy không hợp lệ"
                );
            }

            return await _proxySqliteService
                .DeleteAsync(id.Trim());
        }

        public Task<int> DeleteByProviderIdAsync(
            string providerId
        )
        {
            if (string.IsNullOrWhiteSpace(providerId))
            {
                return Task.FromResult(0);
            }

            return _proxySqliteService
                .DeleteByProviderIdAsync(
                    providerId.Trim()
                );
        }
    }
}
