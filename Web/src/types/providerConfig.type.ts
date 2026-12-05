export type ProviderConfigTabKey = 'proxy' | 'gmail' | 'phone'
export type ProviderHttpMethod = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'

export type CodeSetItem = {
  value: string
  tag?: string
  quota: number
  quotaMin?: number
  quotaMax?: number
  enabled: boolean
}
export type CodeSetConfig = { id: string; name: string; codes: CodeSetItem[] }
export type ScheduleGroup = { id: string; name: string; positions: string }
export type ScheduleConfig = { id: string; name: string; cycleLength: number; groups: ScheduleGroup[] }
export type FallbackItem = { id: string; variable: 'code' | 'account' | 'password' | 'proxy'; value: string; enabled: boolean }

export type ProviderApiKey = {
  id: string
  name: string
  apiKey: string
  deviceId: string
}

export type BaseProvider = {
  id?: string
  name: string
  enabled: boolean
  priority: number
  baseUrl: string
  switchProviderWhenFailed: boolean
  failedCallsBeforeSwitch: number
  balanceEnabled: boolean
  getBalanceMethod: ProviderHttpMethod
  getBalanceUrl: string
  getBalanceBearerToken: string
  getBalanceHeaders: string
  getBalanceBody: string
  balanceResponsePath: string
  balanceCurrency: string
}

export type ProxyProvider = BaseProvider & {
  apiKeys: ProviderApiKey[]
  proxyAuthenticationEnabled: boolean
  proxyFormat: string
  proxyCustomFormat: string
  proxyUsername: string
  proxyPassword: string
  proxyBasePort: number
  proxyBandwidthLimitMbps: number
  getProxyMethod: ProviderHttpMethod
  getProxyBearerToken: string
  getProxyHeaders: string
  getProxyBody: string
  getProxyUrl: string
  proxyResponsePath: string
  getProxyRetryPerProvider: number
  getProxyDelaySeconds: number
}

export type OtpProvider = BaseProvider & {
  apiKey: string
  serviceCode: string
  getOtpMethod: ProviderHttpMethod
  getOtpBearerToken: string
  getOtpHeaders: string
  getOtpBody: string
  getOtpUrl: string
  otpResponsePath: string
  getOtpRetryPerProvider: number
  getOtpDelaySeconds: number
}

export type GmailProvider = OtpProvider & {
  getAccountMethod: ProviderHttpMethod
  getAccountBearerToken: string
  getAccountHeaders: string
  getAccountBody: string
  getAccountUrl: string
  accountResponsePath: string
  getAccountRequestIdResponsePath: string
  getAccountRetryPerProvider: number
  getAccountDelaySeconds: number
}

export type PhoneProvider = OtpProvider & {
  getPhoneMethod: ProviderHttpMethod
  getPhoneBearerToken: string
  getPhoneHeaders: string
  getPhoneBody: string
  getPhoneUrl: string
  phoneResponsePath: string
  getPhoneRequestIdResponsePath: string
  getPhoneRetryPerProvider: number
  getPhoneDelaySeconds: number
}

export type ProviderSettings<TProvider extends BaseProvider> = {
  providers: TProvider[]
}

export type ProviderConfig = {
  fallbacks: FallbackItem[]
  modem: { baseUrl: string; username: string; password: string }
  ipLookup: { providers: IpLookupProvider[] }
  proxy: ProviderSettings<ProxyProvider>
  gmail: ProviderSettings<GmailProvider>
  phone: ProviderSettings<PhoneProvider>
  codeConfigs: CodeSetConfig[]
  scheduleConfigs: ScheduleConfig[]
}

export type IpLookupProvider = {
  id: string
  name: string
  enabled: boolean
  priority: number
  baseUrl: string
  url: string
  method: 'GET' | 'POST'
  bearerToken: string
  headers: string
  body: string
  ispPath: string
  provincePath: string
  locationPaths: string
  locationSeparator: string
}

export type ProviderBalance = {
  providerId: string
  providerName: string
  providerType: ProviderConfigTabKey
  balance?: number | null
  currency: string
  success: boolean
  errorMessage: string
  checkedAt: string
}

