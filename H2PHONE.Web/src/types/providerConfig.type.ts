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
export type FallbackItem = { id: string; variable: 'code' | 'account' | 'password'; value: string; enabled: boolean }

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
  balanceEnabled: boolean
  getBalanceMethod: ProviderHttpMethod
  getBalanceUrl: string
  getBalanceBearerToken: string
  getBalanceHeaders: string
  getBalanceBody: string
  balanceResponsePath: string
  balanceCurrency: string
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

export type ProxyProvider = BaseProvider & {
  apiKeys: ProviderApiKey[]
  getProxyMethod: ProviderHttpMethod
  getProxyBearerToken: string
  getProxyHeaders: string
  getProxyBody: string
  getProxyUrl: string
  proxyResponsePath: string
  getProxyRetryPerProvider: number
  getProxyDelaySeconds: number
}

export type GmailProvider = BaseProvider & {
  apiKey: string
  serviceCode: string
  getAccountMethod: ProviderHttpMethod
  getAccountBearerToken: string
  getAccountHeaders: string
  getAccountBody: string
  getAccountUrl: string
  getOtpMethod: ProviderHttpMethod
  getOtpBearerToken: string
  getOtpHeaders: string
  getOtpBody: string
  getOtpUrl: string
  accountResponsePath: string
  getAccountRequestIdResponsePath: string
  otpResponsePath: string
  getAccountRetryPerProvider: number
  getAccountDelaySeconds: number
  getOtpRetryPerProvider: number
  getOtpDelaySeconds: number
  getOtpFailedCyclesBeforeSwitch: number
}

export type PhoneProvider = BaseProvider & {
  apiKey: string
  serviceCode: string
  getPhoneMethod: ProviderHttpMethod
  getPhoneBearerToken: string
  getPhoneHeaders: string
  getPhoneBody: string
  getPhoneUrl: string
  getOtpMethod: ProviderHttpMethod
  getOtpBearerToken: string
  getOtpHeaders: string
  getOtpBody: string
  getOtpUrl: string
  phoneResponsePath: string
  getPhoneRequestIdResponsePath: string
  otpResponsePath: string
  getPhoneRetryPerProvider: number
  getPhoneDelaySeconds: number
  getOtpRetryPerProvider: number
  getOtpDelaySeconds: number
}

export type ProviderConfig = {
  fallbacks: FallbackItem[]
  modem: { baseUrl: string; username: string; password: string }
  proxy: {
    providers: ProxyProvider[]
  }
  gmail: {
    providers: GmailProvider[]
  }
  phone: {
    providers: PhoneProvider[]
  }
  codeConfigs: CodeSetConfig[]
  scheduleConfigs: ScheduleConfig[]
}

