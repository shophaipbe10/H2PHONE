import { useEffect, useState } from 'react'
import { HubConnectionState } from '@microsoft/signalr'
import { getSignalRConnection, startSignalRConnection } from '@/utils/signalRConnectionManager'

export type RealtimeStatus = 'connecting' | 'online' | 'offline'

const mapConnectionState = (state: HubConnectionState): RealtimeStatus => {
  if (state === HubConnectionState.Connected) return 'online'
  if (state === HubConnectionState.Connecting || state === HubConnectionState.Reconnecting) return 'connecting'
  return 'offline'
}

export const useSignalRStatus = (hubPath: string) => {
  const [status, setStatus] = useState<RealtimeStatus>(() => {
    return mapConnectionState(getSignalRConnection({ hubPath }).state)
  })

  useEffect(() => {
    let active = true
    const connection = getSignalRConnection({ hubPath })
    const updateStatus = (nextStatus: RealtimeStatus) => {
      if (active) setStatus(nextStatus)
    }

    connection.onreconnecting(() => updateStatus('connecting'))
    connection.onreconnected(() => updateStatus('online'))
    connection.onclose(() => updateStatus('offline'))

    startSignalRConnection({ hubPath })
      .then(() => updateStatus('online'))
      .catch(() => updateStatus('offline'))

    return () => {
      active = false
    }
  }, [hubPath])

  return status
}
