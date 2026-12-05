import type { ProviderConfig } from '@/types/providerConfig.type'

export const formatJsonString = (value: string): string => {
  if (!value.trim()) return value

  try {
    return JSON.stringify(JSON.parse(value), null, 2)
  } catch {
    return value
  }
}

const isRequestJsonField = (key: string) => key === 'headers' || key === 'body' || key.endsWith('Headers') || key.endsWith('Body')

const formatRequestJsonFields = <T extends object>(value: T): T =>
  Object.fromEntries(
    Object.entries(value).map(([key, fieldValue]) => [
      key,
      isRequestJsonField(key) && typeof fieldValue === 'string' ? formatJsonString(fieldValue) : fieldValue,
    ]),
  ) as T

export const formatProviderRequestJson = (config: ProviderConfig): ProviderConfig => ({
  ...config,
  ipLookup: {
    ...config.ipLookup,
    providers: config.ipLookup.providers.map(formatRequestJsonFields),
  },
  proxy: {
    ...config.proxy,
    providers: config.proxy.providers.map(formatRequestJsonFields),
  },
  gmail: {
    ...config.gmail,
    providers: config.gmail.providers.map(formatRequestJsonFields),
  },
  phone: {
    ...config.phone,
    providers: config.phone.providers.map(formatRequestJsonFields),
  },
})
