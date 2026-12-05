import type { MirrorState } from '@/types/deviceMirror.types'

export type DeviceMirrorConnectionStatus = 'idle' | 'connecting' | 'online' | 'offline'

export type DeviceMirrorConnectionSnapshot = {
  status: DeviceMirrorConnectionStatus
  activeConnections: number
  onlineConnections: number
}

const connectionStates = new Map<string, MirrorState>()
const listeners = new Set<() => void>()

let snapshot: DeviceMirrorConnectionSnapshot = {
  status: 'idle',
  activeConnections: 0,
  onlineConnections: 0,
}

const createSnapshot = (): DeviceMirrorConnectionSnapshot => {
  const states = [...connectionStates.values()]
  const activeConnections = states.length
  const onlineConnections = states.filter((state) => state === 'online').length

  if (activeConnections === 0) return { status: 'idle', activeConnections, onlineConnections }
  if (onlineConnections === activeConnections) return { status: 'online', activeConnections, onlineConnections }
  if (states.some((state) => state === 'connecting' || state === 'reconnecting')) {
    return { status: 'connecting', activeConnections, onlineConnections }
  }

  return { status: 'offline', activeConnections, onlineConnections }
}

const notifyIfChanged = () => {
  const nextSnapshot = createSnapshot()
  if (
    nextSnapshot.status === snapshot.status
    && nextSnapshot.activeConnections === snapshot.activeConnections
    && nextSnapshot.onlineConnections === snapshot.onlineConnections
  ) return

  snapshot = nextSnapshot
  listeners.forEach((listener) => listener())
}

export const setDeviceMirrorConnectionState = (deviceId: string, state: MirrorState) => {
  if (connectionStates.get(deviceId) === state) return
  connectionStates.set(deviceId, state)
  notifyIfChanged()
}

export const removeDeviceMirrorConnectionState = (deviceId: string) => {
  if (!connectionStates.delete(deviceId)) return
  notifyIfChanged()
}

export const subscribeDeviceMirrorConnection = (listener: () => void) => {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export const getDeviceMirrorConnectionSnapshot = () => snapshot
