import { useSyncExternalStore } from 'react'
import {
  getDeviceMirrorConnectionSnapshot,
  subscribeDeviceMirrorConnection,
} from '@/cache/deviceMirrorConnectionStore'

export const useDeviceMirrorWebSocketStatus = () => useSyncExternalStore(
  subscribeDeviceMirrorConnection,
  getDeviceMirrorConnectionSnapshot,
  getDeviceMirrorConnectionSnapshot,
)
