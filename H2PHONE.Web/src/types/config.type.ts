export type ConfigTabKey = 'proxy' | 'gmail' | 'phone'

export type LinkSetItem = { value: string; quota: number; enabled: boolean }
export type LinkSetConfig = { id: string; name: string; links: LinkSetItem[] }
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
  switchProviderWhenAllDevicesFailed: boolean
}

export type ProxyProvider = BaseProvider & {
  apiKeys: ProviderApiKey[]
  getProxyUrl: string
  proxyResponsePath: string
  getProxyRetryPerProvider: number
  getProxyDelaySeconds: number
}

export type GmailProvider = BaseProvider & {
  apiKey: string
  serviceCode: string
  getAccountUrl: string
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
  getPhoneUrl: string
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
  linkConfigs: LinkSetConfig[]
  scheduleConfigs: ScheduleConfig[]
}

