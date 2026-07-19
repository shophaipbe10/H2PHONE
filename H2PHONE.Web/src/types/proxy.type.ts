export type ProxyDeviceConfig = {
  id?: string
  deviceId: string
  providerId: string
  providerApiKeyId: string
  proxy: string
  note?: string
  enabled: boolean
}

export type ProxyDeviceConfigsState = {
  deviceConfigs: ProxyDeviceConfig[]
}
