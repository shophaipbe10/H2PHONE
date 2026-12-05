export type DeviceModel = {
  deviceId?: string
  serialNo?: string

  isCloseRequired?: boolean
  backupNote?: string | null
  hasSimCardInserted?: boolean
  isChecked?: boolean

  status?: number
  actionStatus?: number

  phoneType?: number
  originOS?: number
  passSafetyNetStr?: string

  backupPackges?: unknown[]
  systemProperties?: Record<string, string> | null
  gmailInfo?: unknown
  topUpInfo?: unknown
  simProperty?: {
    subScriberId?: string
    iccid?: string
    simOperatorCode?: string
  } | null

  googleEmail?: string | null
  packages?: unknown
  licenses?: unknown
  note?: string
  name?: string | null

  brand?: string
  model?: string
  release?: string
  sdk?: string
  androidId?: string

  baseband?: string
  bootloader?: string
  board?: string
  hardware?: string
  manufacturer?: string
  product?: string
  platform?: string
  code?: string

  imei?: string
  imei1?: string
  iccid?: string
  eid?: string | null
  imsi?: string
  simPhoneNumber?: string
  simOperatorNumeric?: string
  simOperatorCountry?: string
  simOperatorName?: string

  countryCode?: string
  timezone?: string

  wifiSSID?: string
  wifiMacAddress?: string
  phoneMacAddress?: string | null
  blueToothMacAddress?: string
  bssid?: string | null

  latitude?: string
  longitude?: string
  altitude?: string | null

  radioVersion?: string | null
  fingerprint?: string
  securityPath?: string
  buildHost?: string
  buildId?: string
  buildDisplayId?: string
  buildIncremental?: string
  buildDescription?: string
  buildDate?: string
  buildDateUtc?: string
  buildFlavor?: string

  gaid?: string
  gsf?: string
  glVendor?: string
  glRenderer?: string
  gpu?: string
  safety_net?: string
  tags?: string

  isUnInstallOnChanger?: boolean
  uninstall_Packages?: string[]

  index?: number
  isHasRemoteScreen?: boolean
  currentSocks?: string

  // BE đôi khi trả PascalCase, giữ lại để tránh mất field khi merge
  DeviceId?: string
  Brand?: string
  Manufacturer?: string
  Model?: string
  Release?: string
  AndroidId?: string
  Imei?: string
  Imei1?: string
  SimOperatorNumeric?: string
  ICCID?: string
  IMSI?: string
  SimPhoneNumber?: string
  Latitude?: string
  Longitude?: string
  WifiSSID?: string
}

export type RandomFormValues = {
  searchBrand?: string
  searchModel?: string
  searchRelease?: string

  countryCode?: string
  carrierValue?: string
  fixedSimCode?: string

  isFakeSim: boolean
  selectPassSafetyNetDevice: boolean
  isFakeDeviceMacAddress: boolean
  isFakeWifiMacAddress: boolean
  isRemoveGGAccountOnChanger: boolean
  isNotWipeGGAccountOnChanger: boolean
  isUnInstallOnChanger: boolean
  isRandomCarrier: boolean
  isChangeTimeZone: boolean
  isFakeLocation: boolean
  isUseManualWifiName: boolean
  isAutoRandom: boolean
  resetFactory: boolean
  setMediaVolumeAfterChange: boolean

  wifiName?: string
  wifiSSID?: string

  brand?: string
  manufacturer?: string
  model?: string
  release?: string
  androidId?: string
  imei?: string
  imei1?: string
  simOperatorNumeric?: string
  iccid?: string
  imsi?: string
  simPhoneNumber?: string
  latitude?: string
  longitude?: string
}

export type RandomDeviceInfoOptions = {
  brand?: string
  model?: string
  release?: string

  countryCode?: string
  countryName?: string
  carrierName?: string
  carrierMnc?: string
  fixedSimCode?: string

  isFakeSim: boolean
  selectPassSafetyNetDevice: boolean
  isFakeDeviceMacAddress: boolean
  isFakeWifiMacAddress: boolean
  isRemoveGGAccountOnChanger: boolean
  isNotWipeGGAccountOnChanger: boolean
  isUnInstallOnChanger: boolean
  isRandomCarrier: boolean
  isChangeTimeZone: boolean
  isFakeLocation: boolean
  isUseManualWifiName: boolean
  isAutoRandom: boolean
  setMediaVolumeAfterChange: boolean

  wifiName?: string
}

export type ChangeDeviceInfoPayload = {
  tempInfo: DeviceModel
  options: RandomDeviceInfoOptions
  resetFactory: boolean
}

export type DeviceRealtimePayload = {
  deviceId: string
  descriptionStatus: string
  errorMessage?: string | null
  updatedAt: string
}

export type DeviceConnectionPayload = {
  deviceId: string
  deviceStatus: string
  updatedAt: string
}

export type DeviceModelChangedPayload = {
  deviceId: string
  model?: string | null
  updatedAt: string
}

export type DeviceModelWithRealtime = DeviceModel & {
  deviceStatus?: string
  descriptionStatus?: string
  errorMessage?: string | null
  updatedAt?: string
}

export type DeviceActionLoading = 'run' | 'stop' | 'stop-after' | 'continue' | null

export type DeviceConfigModel = {
  setMediaVolumeAfterChange?: boolean
  serial?: string
  name?: string

  isFakeSim?: boolean
  isFakeDeviceMacAddress?: boolean
  isFakeWifiMacAddress?: boolean

  isRemoveGGAccountOnChanger?: boolean
  isNotWipeGGAccountOnChanger?: boolean
  isUnInstallOnChanger?: boolean

  countryCode?: string
  countryName?: string
  carrierName?: string
  fixedSimCode?: string

  selectPassSafetyNetDevice?: boolean
  isChangeTimeZone?: boolean
  isFakeLocation?: boolean
  isRandomCarrier?: boolean
  isUseManualWifiName?: boolean
  wifiName?: string

  wipe_Packages?: string[]
  uninstall_Packages?: string[]
  backup_Packages?: string[]
}
