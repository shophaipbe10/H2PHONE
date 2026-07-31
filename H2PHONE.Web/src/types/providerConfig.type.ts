export type ProviderConfigTabKey = 'proxy' | 'gmail' | 'phone'
export type ProviderHttpMethod = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'

export type CodeSetItem = {
  value: string
  quota: number
  quotaMin?: number
  quotaMax?: number
  enabled: boolean
}
export type CodeSetConfig = { id: string; name: string; codes: CodeSetItem[] }
export type ScheduleGroup = { id: string; name: string; positions: string }
export type ScheduleConfig = { id: string; name: string; cycleLength: number; groups: ScheduleGroup[] }

export type ProviderApiKey = {
  id: string
  name: string
  apiKey: string
}

export type BaseProvider = {
  id?: string
  name: string
  enabled: boolean
  priority: number
  switchProviderWhenFailed: boolean
}

export type ProxyProvider = BaseProvider & {
  apiKeys: ProviderApiKey[]
  getProxyMethod: ProviderHttpMethod
  getProxyUrl: string
  proxyResponsePath: string
  getProxyRetryPerProvider: number
  getProxyDelaySeconds: number
}

export type GmailProvider = BaseProvider & {
  apiKey: string
  serviceCode: string
  getAccountMethod: ProviderHttpMethod
  getAccountUrl: string
  getOtpMethod: ProviderHttpMethod
  getOtpUrl: string
  accountResponsePath: string
  requestIdResponsePath: string
  otpResponsePath: string
  getAccountRetryPerProvider: number
  getAccountDelaySeconds: number
  getOtpRetryPerProvider: number
  getOtpDelaySeconds: number
}

export type PhoneProvider = BaseProvider & {
  apiKey: string
  serviceCode: string
  getPhoneMethod: ProviderHttpMethod
  getPhoneUrl: string
  getOtpMethod: ProviderHttpMethod
  getOtpUrl: string
  phoneResponsePath: string
  requestIdResponsePath: string
  otpResponsePath: string
  getPhoneRetryPerProvider: number
  getPhoneDelaySeconds: number
  getOtpRetryPerProvider: number
  getOtpDelaySeconds: number
}

export type ProviderConfig = {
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

