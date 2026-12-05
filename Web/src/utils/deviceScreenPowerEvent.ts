export const DEVICE_SCREEN_POWER_TOGGLED_EVENT = 'h2phone:device-screen-power-toggled'

export type DeviceScreenPowerAction = 'toggle' | 'on' | 'off'

export type DeviceScreenPowerEventDetail = {
  deviceId: string
  action: DeviceScreenPowerAction
}

export const getScreenPowerAction = (command: string): DeviceScreenPowerAction | null => {
  const normalized = command
    .trim()
    .replace(/^adb\s+/i, '')
    .replace(/\s+/g, ' ')
    .toUpperCase()
  if (/^SHELL INPUT KEYEVENT (?:KEYCODE_POWER|26)$/.test(normalized)) return 'toggle'
  if (/^SHELL INPUT KEYEVENT (?:KEYCODE_WAKEUP|224)$/.test(normalized)) return 'on'
  if (/^SHELL INPUT KEYEVENT (?:KEYCODE_SLEEP|223)$/.test(normalized)) return 'off'
  return null
}

export const getScreenPowerOffFromDumpsys = (output: string): boolean | null => {
  const displayState = output.match(/Display Power:\s*state=(ON|OFF)/i)?.[1]?.toUpperCase()
  if (displayState) return displayState === 'OFF'

  const wakefulness = output.match(/mWakefulness=(Awake|Asleep|Dozing)/i)?.[1]?.toLowerCase()
  if (wakefulness) return wakefulness !== 'awake'

  const screenOn = output.match(/mScreenOn=(true|false)/i)?.[1]?.toLowerCase()
  if (screenOn) return screenOn === 'false'

  return null
}

export const notifyDeviceScreenPowerChanged = (deviceId: string, action: DeviceScreenPowerAction) => {
  window.dispatchEvent(
    new CustomEvent<DeviceScreenPowerEventDetail>(DEVICE_SCREEN_POWER_TOGGLED_EVENT, {
      detail: { deviceId, action },
    }),
  )
}
