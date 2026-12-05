import * as signalR from '@microsoft/signalr'

const SIGNALR_URL = import.meta.env.VITE_SIGNALR_URL.replace(/\/$/, '')

type SignalRConnectionOptions = {
  hubPath: string
  withCredentials?: boolean
  logLevel?: signalR.LogLevel
}

const connectionMap = new Map<string, signalR.HubConnection>()
const startPromiseMap = new Map<string, Promise<void>>()

const buildConnectionKey = (hubPath: string) => {
  return hubPath
}

export const getSignalRConnection = ({
  hubPath,
  withCredentials = true,
  logLevel = signalR.LogLevel.Information,
}: SignalRConnectionOptions) => {
  const connectionKey = buildConnectionKey(hubPath)

  const existedConnection = connectionMap.get(connectionKey)

  if (existedConnection) {
    return existedConnection
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl(`${SIGNALR_URL}${hubPath}`, {
      withCredentials,
    })
    .withAutomaticReconnect()
    .configureLogging(logLevel)
    .build()

  connectionMap.set(connectionKey, connection)

  return connection
}

export const startSignalRConnection = async (options: SignalRConnectionOptions) => {
  const connection = getSignalRConnection(options)
  const connectionKey = buildConnectionKey(options.hubPath)

  if (connection.state === signalR.HubConnectionState.Connected) {
    return connection
  }

  if (connection.state === signalR.HubConnectionState.Connecting) {
    const currentStartPromise = startPromiseMap.get(connectionKey)

    if (currentStartPromise) {
      await currentStartPromise
    }

    return connection
  }

  if (connection.state === signalR.HubConnectionState.Reconnecting) {
    return connection
  }

  const startPromise = connection
    .start()
    .then(() => {
      console.log(`SignalR connected: ${options.hubPath}`)
    })
    .catch((error) => {
      console.error(`SignalR connect failed: ${options.hubPath}`, error)
      throw error
    })
    .finally(() => {
      startPromiseMap.delete(connectionKey)
    })

  startPromiseMap.set(connectionKey, startPromise)

  await startPromise

  return connection
}

export const stopSignalRConnection = async (hubPath: string) => {
  const connectionKey = buildConnectionKey(hubPath)
  const connection = connectionMap.get(connectionKey)

  if (!connection) {
    return
  }

  if (connection.state === signalR.HubConnectionState.Disconnected) {
    return
  }

  await connection.stop()
}

export const removeSignalRConnection = async (hubPath: string) => {
  const connectionKey = buildConnectionKey(hubPath)
  const connection = connectionMap.get(connectionKey)

  if (!connection) {
    return
  }

  if (connection.state !== signalR.HubConnectionState.Disconnected) {
    await connection.stop()
  }

  connectionMap.delete(connectionKey)
  startPromiseMap.delete(connectionKey)
}
