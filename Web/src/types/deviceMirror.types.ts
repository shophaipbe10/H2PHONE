export type MirrorSize = {
  width: number
  height: number
}

export type MirrorState = 'connecting' | 'reconnecting' | 'online' | 'error'

export type MirrorControlPoint = {
  x: number
  y: number
  time: number
}

export type DeviceMirrorDisplaySettings = {
  activeWidth: number
  inactiveWidth: number
  inactiveQuality: number
  inactiveFps: number
  deviceLabelOpacity: number
  deviceLabelColor: string
  deviceCodeVisible: boolean
  deviceIdVisible: boolean
  runningCodeVisible: boolean
  groupByWorkflow: boolean
  screenGap: number
  smallScreenLayout: 'auto' | 'fixed'
  fixedColumns: number
}

export type DeviceMirrorStreamOptions = {
  maxSize: number
  maxFps: number
}

export type DeviceMirrorActionKey =
  | 'refresh'
  | 'settings'
  | 'wifi-settings'
  | 'rename'
  | 'reboot'
  | 'install'
  | 'import'
  | 'export'
  | 'adb'
  | 'workflow'
  | 'power'
  | 'rotate'
  | 'delete'

export type DeviceMirrorNavigationKey = 'KEYCODE_APP_SWITCH' | 'KEYCODE_HOME' | 'KEYCODE_BACK'
