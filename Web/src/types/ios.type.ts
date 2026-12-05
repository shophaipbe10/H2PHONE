export type IosTransport = 'usb' | 'wifi'

export type IosUsbDevice = { udid: string }

export type IosConnection = {
  id: string
  transport: 'usb' | 'wifi'
  endpoint: string
  udid?: string
  deviceName: string
}

export type ConnectIosPayload = {
  transport: IosTransport
  udid?: string
  address?: string
  port?: number
  pairingCode: string
}
