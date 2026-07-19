import type { DeviceModel, DeviceModelWithRealtime } from '@/types/devices.types'

export const getDeviceKey = (device?: DeviceModelWithRealtime | DeviceModel | null) => {
  return device?.deviceId || device?.DeviceId || device?.serialNo || ''
}

export const getActionStatusText = (record?: DeviceModelWithRealtime | null) => {
  if (!record) return 'Idle'
  if (record.descriptionStatus) return record.descriptionStatus
  if (record.actionStatus && record.actionStatus !== 0) return 'Đang xử lý'

  return 'Idle'
}

export const getActionStatusColor = (record?: DeviceModelWithRealtime | null) => {
  if (!record) return 'default'
  if (record.errorMessage) return 'error'

  const descriptionStatus = record.descriptionStatus?.trim().toLowerCase()

  if (!descriptionStatus) {
    return record.actionStatus && record.actionStatus !== 0 ? 'processing' : 'default'
  }

  const isError = ['lỗi', 'thất bại', 'failed', 'fail'].some((keyword) => descriptionStatus.includes(keyword))

  if (isError) return 'error'

  const isSuccess = ['thành công', 'hoàn thành', 'success', 'sẵn sàng', 'idle'].some((keyword) => descriptionStatus.includes(keyword))

  if (isSuccess) return 'success'

  return 'processing'
}

export const getPhoneStatusText = (record?: DeviceModelWithRealtime | null) => {
  if (!record) return 'Không rõ'
  if (record.deviceStatus) return record.deviceStatus

  switch (record.status) {
    case 0:
      return 'Online'
    case 1:
    case -1:
      return 'Offline'
    case 2:
      return 'Recovery'
    default:
      return 'Không rõ'
  }
}

export const getPhoneStatusColor = (record?: DeviceModelWithRealtime | null) => {
  if (!record) return 'default'

  const deviceStatus = record.deviceStatus?.trim().toLowerCase()

  if (deviceStatus === 'online') return 'success'
  if (deviceStatus === 'offline') return 'error'
  if (deviceStatus === 'recovery') return 'warning'

  switch (record.status) {
    case 0:
      return 'success'
    case 1:
    case -1:
      return 'error'
    case 2:
      return 'warning'
    default:
      return 'default'
  }
}
