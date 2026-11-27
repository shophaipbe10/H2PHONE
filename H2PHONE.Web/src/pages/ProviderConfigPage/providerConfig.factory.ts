import type {
  BaseProvider,
  ProviderConfig,
  ProviderConfigTabKey,
  GmailProvider,
  PhoneProvider,
  ProviderApiKey,
  ProxyProvider,
  IpLookupProvider,
} from '@/types/providerConfig.type'
import { formatCommaSeparatedValues } from '@/utils/formatCommaSeparatedValues'

export const createProviderApiKey = (name = ''): ProviderApiKey => ({
  id: crypto.randomUUID(),
  name,
  apiKey: '',
  deviceId: '',
})

export const createIpLookupProvider = (index: number): IpLookupProvider => ({
  id: crypto.randomUUID(),
  name: `Nhà cung cấp IP ${index + 1}`,
  enabled: false,
  priority: index,
  baseUrl: '',
  url: '{{baseUrl}}',
  method: 'GET',
  bearerToken: '',
  headers: '',
  body: '',
  ispPath: '',
  provincePath: '',
  locationPaths: '',
  locationSeparator: ', ',
})

const createDefaultIpLookupProvider = (): IpLookupProvider => ({
  ...createIpLookupProvider(0),
  name: 'BulkGeoIP',
  enabled: true,
  baseUrl: 'https://bulkgeoip.com/api',
  url: '{{baseUrl}}/geoip.php',
  method: 'POST',
  body: '{"ips":["{{host}}"]}',
  ispPath: 'results.{{host}}.records.isp',
  provincePath: 'results.{{host}}.records.region.name',
  locationPaths: 'results.{{host}}.records.city\nresults.{{host}}.records.region.name\nresults.{{host}}.records.country_name',
})

export const createBaseProvider = (name = ''): BaseProvider => ({
  name,
  enabled: true,
  priority: 0,
  baseUrl: '',
  switchProviderWhenFailed: true,
  failedCallsBeforeSwitch: 2,
  balanceEnabled: false,
  getBalanceMethod: 'GET',
  getBalanceUrl: '{{baseUrl}}',
  getBalanceBearerToken: '',
  getBalanceHeaders: '',
  getBalanceBody: '',
  balanceResponsePath: 'data.balance',
  balanceCurrency: 'VND',
})

export const createProxyProvider = (name = '', index = 0): ProxyProvider => ({
  ...createBaseProvider(name),
  apiKeys: [createProviderApiKey('Key 1')],
  proxyAuthenticationEnabled: false,
  proxyFormat: 'none',
  proxyCustomFormat: '',
  proxyUsername: '',
  proxyPassword: '',
  proxyBasePort: 30000 + index * 100,
  proxyBandwidthLimitMbps: 0,
  getProxyMethod: 'GET',
  getProxyBearerToken: '',
  getProxyHeaders: '',
  getProxyBody: '',
  getProxyUrl: '{{baseUrl}}',
  proxyResponsePath: 'data.proxy',
  getProxyRetryPerProvider: 3,
  getProxyDelaySeconds: 3,
})

export const createGmailProvider = (name = ''): GmailProvider => ({
  ...createBaseProvider(name),
  apiKey: '',
  serviceCode: '',
  getAccountMethod: 'GET',
  getAccountBearerToken: '',
  getAccountHeaders: '',
  getAccountBody: '',
  getAccountUrl: '{{baseUrl}}',
  getOtpMethod: 'GET',
  getOtpBearerToken: '',
  getOtpHeaders: '',
  getOtpBody: '',
  getOtpUrl: '{{baseUrl}}',
  accountResponsePath: 'data.email',
  getAccountRequestIdResponsePath: 'data.id',
  otpResponsePath: 'data.code',
  getAccountRetryPerProvider: 3,
  getAccountDelaySeconds: 3,
  getOtpRetryPerProvider: 10,
  getOtpDelaySeconds: 5,
})

export const createPhoneProvider = (name = ''): PhoneProvider => ({
  ...createBaseProvider(name),
  apiKey: '',
  serviceCode: '',
  getPhoneMethod: 'GET',
  getPhoneBearerToken: '',
  getPhoneHeaders: '',
  getPhoneBody: '',
  getPhoneUrl: '{{baseUrl}}',
  getOtpMethod: 'GET',
  getOtpBearerToken: '',
  getOtpHeaders: '',
  getOtpBody: '',
  getOtpUrl: '{{baseUrl}}',
  phoneResponsePath: 'data.phone',
  getPhoneRequestIdResponsePath: 'data.id',
  otpResponsePath: 'data.code',
  getPhoneRetryPerProvider: 3,
  getPhoneDelaySeconds: 3,
  getOtpRetryPerProvider: 10,
  getOtpDelaySeconds: 5,
})

export const createProviderByType = (type: ProviderConfigTabKey, index: number) => {
  if (type === 'proxy') {
    return createProxyProvider(`Nhà cung cấp proxy ${index + 1}`, index)
  }

  if (type === 'gmail') {
    return createGmailProvider(`Nhà cung cấp Gmail ${index + 1}`)
  }

  return createPhoneProvider(`Nhà cung cấp số điện thoại ${index + 1}`)
}

export const createInitialProviderConfig = (): ProviderConfig => ({
  fallbacks: [],
  modem: { baseUrl: '', username: '', password: '' },
  ipLookup: { providers: [createDefaultIpLookupProvider()] },
  proxy: {
    providers: [],
  },
  gmail: {
    providers: [],
  },
  phone: {
    providers: [],
  },
  codeConfigs: [],
  scheduleConfigs: [],
})

const normalizeBaseProvider = <T extends BaseProvider>(provider: T): T => ({
  ...provider,
  baseUrl: provider.baseUrl ?? '',
  balanceEnabled: provider.balanceEnabled ?? false,
  getBalanceMethod: provider.getBalanceMethod ?? 'GET',
  getBalanceUrl: provider.getBalanceUrl ?? '',
  getBalanceBearerToken: provider.getBalanceBearerToken ?? '',
  getBalanceHeaders: provider.getBalanceHeaders ?? '',
  getBalanceBody: provider.getBalanceBody ?? '',
  balanceResponsePath: provider.balanceResponsePath ?? 'data.balance',
  balanceCurrency: provider.balanceCurrency ?? 'VND',
  failedCallsBeforeSwitch: provider.failedCallsBeforeSwitch ?? 1,
})

export const normalizeProviderConfig = (config?: ProviderConfig): ProviderConfig => ({
  fallbacks: (config?.fallbacks ?? []).map((item) => ({ id: item.id, variable: item.variable, value: item.value ?? '', enabled: item.enabled ?? true })),
  modem: { baseUrl: config?.modem?.baseUrl ?? '', username: config?.modem?.username ?? '', password: config?.modem?.password ?? '' },
  ipLookup: { providers: (config?.ipLookup?.providers ?? [createDefaultIpLookupProvider()]).map((provider) => ({
    ...provider,
    url: provider.url?.replace(/(?<!\{)\{(?:ip|host)\}(?!\})/gi, '{{host}}') ?? '',
    body: provider.body?.replace(/(?<!\{)\{(?:ip|host)\}(?!\})/gi, '{{host}}') ?? '',
    ispPath: provider.ispPath?.replace(/(?<!\{)\{(?:ip|host)\}(?!\})/gi, '{{host}}') ?? '',
    locationPaths: provider.locationPaths?.replace(/(?<!\{)\{(?:ip|host)\}(?!\})/gi, '{{host}}') ?? '',
    provincePath: provider.provincePath?.replace(/(?<!\{)\{(?:ip|host)\}(?!\})/gi, '{{host}}') ?? '',
  })) },
  proxy: {
    providers: (config?.proxy?.providers ?? []).map((provider, index) => normalizeBaseProvider({
      ...provider,
      apiKeys: (provider.apiKeys ?? []).map((apiKey) => ({ ...apiKey, deviceId: apiKey.deviceId ?? '' })),
      proxyAuthenticationEnabled: provider.proxyAuthenticationEnabled ?? false,
      proxyFormat: provider.proxyAuthenticationEnabled ? (provider.proxyFormat ?? 'host:port:username:password').replaceAll('ip', 'host') : 'none',
      proxyCustomFormat: (provider.proxyCustomFormat ?? '').replaceAll('{ip}', '{host}'),
      proxyUsername: provider.proxyUsername ?? '',
      proxyPassword: provider.proxyPassword ?? '',
      proxyBasePort: provider.proxyBasePort || 30000 + index * 100,
      proxyBandwidthLimitMbps: provider.proxyBandwidthLimitMbps ?? 0,
      getProxyMethod: provider.getProxyMethod ?? 'GET',
    })),
  },
  gmail: {
    providers: (config?.gmail?.providers ?? []).map((provider) => {
      const legacyProvider = provider as GmailProvider & { apiKeys?: ProviderApiKey[]; getOtpFailedCyclesBeforeSwitch?: number }
      const { apiKeys: legacyApiKeys, getOtpFailedCyclesBeforeSwitch, ...providerWithoutLegacyKeys } = legacyProvider

      return normalizeBaseProvider({
        ...providerWithoutLegacyKeys,
        apiKey: provider.apiKey || legacyApiKeys?.[0]?.apiKey || '',
        getAccountMethod: provider.getAccountMethod ?? 'GET',
        getOtpMethod: provider.getOtpMethod ?? 'GET',
        failedCallsBeforeSwitch: provider.failedCallsBeforeSwitch ?? getOtpFailedCyclesBeforeSwitch ?? 1,
      })
    }),
  },
  phone: {
    providers: (config?.phone?.providers ?? []).map((provider) => {
      const legacyProvider = provider as PhoneProvider & { apiKeys?: ProviderApiKey[] }
      const { apiKeys: legacyApiKeys, ...providerWithoutLegacyKeys } = legacyProvider

      return normalizeBaseProvider({
        ...providerWithoutLegacyKeys,
        apiKey: provider.apiKey || legacyApiKeys?.[0]?.apiKey || '',
        getPhoneMethod: provider.getPhoneMethod ?? 'GET',
        getOtpMethod: provider.getOtpMethod ?? 'GET',
      })
    }),
  },
  codeConfigs: (config?.codeConfigs ?? []).map((codeConfig) => ({
    ...codeConfig,
    codes: codeConfig.codes.map((code) => ({
      ...code,
      tag: code.tag ?? '',
      quotaMin: code.quotaMin ?? code.quota,
      quotaMax: code.quotaMax ?? code.quota,
      enabled: code.enabled ?? true,
    })),
  })),
  scheduleConfigs: (config?.scheduleConfigs ?? []).map((scheduleConfig) => ({
    ...scheduleConfig,
    groups: (scheduleConfig.groups ?? []).map((group) => ({
      ...group,
      positions: formatCommaSeparatedValues(group.positions),
    })),
  })),
})
