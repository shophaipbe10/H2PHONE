import type { ProxyDeviceConfig } from '@/types/proxy.type'

export const createProxyDeviceConfig = (providerId: string, providerApiKeyId: string): ProxyDeviceConfig => ({
  deviceId: '',
  providerId,
  providerApiKeyId,
  proxy: '',
  note: '',
  enabled: true,
})
