import type {
  DeviceConnectionPayload,
  DeviceModelChangedPayload,
  DeviceModelWithRealtime,
  DeviceRealtimePayload,
} from '@/types/devices.types'
import { getDeviceKey } from '@/utils/device'

export const patchDeviceActionStatus = (draft: DeviceModelWithRealtime[], payload: DeviceRealtimePayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.descriptionStatus = payload.descriptionStatus
  device.errorMessage = payload.errorMessage ?? null
  device.updatedAt = payload.updatedAt
}

export const patchDeviceConnectionStatus = (draft: DeviceModelWithRealtime[], payload: DeviceConnectionPayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.deviceStatus = payload.deviceStatus
  device.updatedAt = payload.updatedAt
}

export const patchDeviceModel = (draft: DeviceModelWithRealtime[], payload: DeviceModelChangedPayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.model = payload.model ?? ''
  device.updatedAt = payload.updatedAt
}
