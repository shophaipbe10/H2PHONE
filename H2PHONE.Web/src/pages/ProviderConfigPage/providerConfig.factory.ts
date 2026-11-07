import type {
  BaseProvider,
  ProviderConfig,
  ProviderConfigTabKey,
  GmailProvider,
  PhoneProvider,
  ProviderApiKey,
  ProxyProvider,
} from '@/types/providerConfig.type'
import { formatCommaSeparatedValues } from '@/utils/formatCommaSeparatedValues'

export const createProviderApiKey = (name = ''): ProviderApiKey => ({
  id: crypto.randomUUID(),
  name,
  apiKey: '',
  deviceId: '',
})

export const createBaseProvider = (name = ''): BaseProvider => ({
  name,
  enabled: true,
  priority: 0,
  baseUrl: '',
  switchProviderWhenFailed: true,
  balanceEnabled: false,
  getBalanceMethod: 'GET',
  getBalanceUrl: '',
  getBalanceBearerToken: '',
  getBalanceHeaders: '',
  getBalanceBody: '',
  balanceResponsePath: 'data.balance',
  balanceCurrency: 'VND',
})

export const createProxyProvider = (name = ''): ProxyProvider => ({
  ...createBaseProvider(name),
  apiKeys: [createProviderApiKey('Key 1')],
  getProxyMethod: 'GET',
  getProxyBearerToken: '',
  getProxyHeaders: '',
  getProxyBody: '',
  getProxyUrl: '',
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
  getAccountUrl: '',
  getOtpMethod: 'GET',
  getOtpBearerToken: '',
  getOtpHeaders: '',
  getOtpBody: '',
  getOtpUrl: '',
  accountResponsePath: 'data.email',
  getAccountRequestIdResponsePath: 'data.id',
  otpResponsePath: 'data.code',
  getAccountRetryPerProvider: 3,
  getAccountDelaySeconds: 3,
  getOtpRetryPerProvider: 10,
  getOtpDelaySeconds: 5,
  getOtpFailedCyclesBeforeSwitch: 1,
})

export const createPhoneProvider = (name = ''): PhoneProvider => ({
  ...createBaseProvider(name),
  apiKey: '',
  serviceCode: '',
  getPhoneMethod: 'GET',
  getPhoneBearerToken: '',
  getPhoneHeaders: '',
  getPhoneBody: '',
  getPhoneUrl: '',
  getOtpMethod: 'GET',
  getOtpBearerToken: '',
  getOtpHeaders: '',
  getOtpBody: '',
  getOtpUrl: '',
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
    return createProxyProvider(`Proxy Provider ${index + 1}`)
  }

  if (type === 'gmail') {
    return createGmailProvider(`Gmail Provider ${index + 1}`)
  }

  return createPhoneProvider(`Phone Provider ${index + 1}`)
}

export const createInitialProviderConfig = (): ProviderConfig => ({
  fallbackCodes: [],
  modem: { baseUrl: '', username: '', password: '' },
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
})

export const normalizeProviderConfig = (config?: ProviderConfig): ProviderConfig => ({
  fallbackCodes: (config?.fallbackCodes?.length
    ? config.fallbackCodes
    : config?.fallbackCode?.trim()
      ? [{ id: crypto.randomUUID(), value: config.fallbackCode.trim(), enabled: true }]
      : []
  ).map((item) => ({ id: item.id, value: item.value ?? '', enabled: item.enabled ?? false })),
  modem: { baseUrl: config?.modem?.baseUrl ?? '', username: config?.modem?.username ?? '', password: config?.modem?.password ?? '' },
  proxy: {
    providers: (config?.proxy?.providers ?? []).map((provider) => normalizeBaseProvider({
      ...provider,
      apiKeys: (provider.apiKeys ?? []).map((apiKey) => ({ ...apiKey, deviceId: apiKey.deviceId ?? '' })),
      getProxyMethod: provider.getProxyMethod ?? 'GET',
    })),
  },
  gmail: {
    providers: (config?.gmail?.providers ?? []).map((provider) => {
      const legacyProvider = provider as GmailProvider & { apiKeys?: ProviderApiKey[] }
      const { apiKeys: legacyApiKeys, ...providerWithoutLegacyKeys } = legacyProvider

      return normalizeBaseProvider({
        ...providerWithoutLegacyKeys,
        apiKey: provider.apiKey || legacyApiKeys?.[0]?.apiKey || '',
        getAccountMethod: provider.getAccountMethod ?? 'GET',
        getOtpMethod: provider.getOtpMethod ?? 'GET',
        getOtpFailedCyclesBeforeSwitch: provider.getOtpFailedCyclesBeforeSwitch ?? 1,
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
