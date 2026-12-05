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
  let status: number | undefined
  switch (payload.deviceStatus.trim().toLowerCase()) {
    case 'online':
      status = 0
      break
    case 'offline':
      status = 1
      break
    case 'recovery':
      status = 5
      break
  }
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) {
    draft.push({
      deviceId: payload.deviceId,
      deviceStatus: payload.deviceStatus,
      status,
      updatedAt: payload.updatedAt,
    })
    return true
  }

  device.deviceStatus = payload.deviceStatus
  if (status !== undefined) device.status = status
  device.updatedAt = payload.updatedAt
  return false
}

export const patchDeviceModel = (draft: DeviceModelWithRealtime[], payload: DeviceModelChangedPayload) => {
  const device = draft.find((item) => getDeviceKey(item) === payload.deviceId)

  if (!device) return

  device.model = payload.model ?? ''
  device.updatedAt = payload.updatedAt
}
