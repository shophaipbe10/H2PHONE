import type { DeviceModel, DeviceModelWithRealtime } from '@/types/devices.types'

export const getDeviceKey = (device?: DeviceModelWithRealtime | DeviceModel | null) => {
  return device?.deviceId || device?.DeviceId || device?.serialNo || ''
}
