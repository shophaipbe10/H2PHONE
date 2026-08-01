export type MirrorSize = {
  width: number
  height: number
}

export type MirrorState = 'connecting' | 'online' | 'error'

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
}

export type DeviceMirrorStreamOptions = {
  maxSize: number
  maxFps: number
}

export type DeviceMirrorActionKey =
  | 'refresh'
  | 'settings'
  | 'rename'
  | 'reboot'
  | 'install'
  | 'import'
  | 'export'
  | 'adb'
  | 'power'
  | 'rotate'

export type DeviceMirrorNavigationKey = 'KEYCODE_APP_SWITCH' | 'KEYCODE_HOME' | 'KEYCODE_BACK'
