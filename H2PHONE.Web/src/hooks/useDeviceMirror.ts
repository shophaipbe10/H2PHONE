import { useCallback, useEffect, useRef, useState } from 'react'
import type { DeviceMirrorStreamOptions, MirrorSize, MirrorState } from '@/types/deviceMirror.types'
import {
  removeDeviceMirrorConnectionState,
  setDeviceMirrorConnectionState,
} from '@/cache/deviceMirrorConnectionStore'

const apiOrigin = import.meta.env.VITE_API_URL.replace(/\/$/, '')
const wsOrigin = apiOrigin.replace(/^http/, 'ws')

const getAvcCodec = (data: Uint8Array) => {
  for (let index = 0; index < data.length - 7; index += 1) {
    const isStartCode = data[index] === 0 && data[index + 1] === 0 && data[index + 2] === 0 && data[index + 3] === 1
    if (isStartCode && (data[index + 4] & 31) === 7) {
      return `avc1.${[data[index + 5], data[index + 6], data[index + 7]].map((value) => value.toString(16).padStart(2, '0')).join('')}`
    }
  }

  return 'avc1.42e01f'
}

export default function useDeviceMirror(serial: string, options: DeviceMirrorStreamOptions, enabled = true) {
  const canvasRef = useRef<HTMLCanvasElement>(null)
  const [streamSize, setStreamSize] = useState<MirrorSize>({ width: 0, height: 0 })
  const [controlSize, setControlSize] = useState<MirrorSize>({ width: 0, height: 0 })
  const [state, setState] = useState<MirrorState>('connecting')
  const [error, setError] = useState('')
  const [retryKey, setRetryKey] = useState(0)
  const reconnectAttemptRef = useRef(0)
  const frameWaitersRef = useRef(new Set<() => void>())

  useEffect(() => {
    if (enabled) setDeviceMirrorConnectionState(serial, state)
    else setDeviceMirrorConnectionState(serial, 'error')
  }, [enabled, serial, state])

  useEffect(() => () => removeDeviceMirrorConnectionState(serial), [serial])

  const retry = useCallback(() => {
    reconnectAttemptRef.current = 0
    setRetryKey((value) => value + 1)
  }, [])

  const waitForNextFrame = useCallback(
    (timeoutMilliseconds = 5000) =>
      new Promise<void>((resolve) => {
        const finish = () => {
          clearTimeout(timeout)
          frameWaitersRef.current.delete(finish)
          resolve()
        }

        frameWaitersRef.current.add(finish)
        const timeout = setTimeout(finish, timeoutMilliseconds)
      }),
    [],
  )

  useEffect(() => {
    if (!enabled) return

    let disposed = false
    let reconnectTimer: ReturnType<typeof setTimeout> | undefined
    let frameWatchdog: ReturnType<typeof setInterval> | undefined
    const connectedAt = Date.now()
    let hasReceivedFrame = false
    let codecConfig: Uint8Array | undefined
    let decoderReady = false
    let awaitingKeyFrame = false
    let renderingContext: CanvasRenderingContext2D | null = null
    const scheduleReconnect = (message: string) => {
      if (disposed || reconnectTimer) return
      if (frameWatchdog) {
        clearInterval(frameWatchdog)
        frameWatchdog = undefined
      }
      setError(message)
      setState('reconnecting')
      const delay = Math.min(1000 * 2 ** Math.min(reconnectAttemptRef.current, 3), 8000)
      reconnectAttemptRef.current += 1
      reconnectTimer = setTimeout(() => {
        reconnectTimer = undefined
        setRetryKey((value) => value + 1)
      }, delay)
    }
    const decoder = new VideoDecoder({
      output(frame) {
        const isFirstFrame = !hasReceivedFrame
        hasReceivedFrame = true
        const canvas = canvasRef.current
        if (canvas) {
          if (canvas.width !== frame.displayWidth) canvas.width = frame.displayWidth
          if (canvas.height !== frame.displayHeight) canvas.height = frame.displayHeight
          renderingContext ??= canvas.getContext('2d')
          renderingContext?.drawImage(frame, 0, 0)
        }
        frame.close()
        const frameWaiters = [...frameWaitersRef.current]
        frameWaitersRef.current.clear()
        frameWaiters.forEach((finish) => finish())
        if (isFirstFrame) {
          reconnectAttemptRef.current = 0
          setError('')
          setState('online')
        }
      },
      error(decoderError) {
        scheduleReconnect(decoderError.message || 'Luồng hình ảnh bị gián đoạn.')
      },
    })
    const query = new URLSearchParams({ maxSize: String(options.maxSize), maxFps: String(options.maxFps) })
    const socket = new WebSocket(`${wsOrigin}/ws/devices/${encodeURIComponent(serial)}/mirror?${query}`)
    socket.binaryType = 'arraybuffer'
    const isReconnecting = reconnectAttemptRef.current > 0
    setState(isReconnecting ? 'reconnecting' : 'connecting')
    if (!isReconnecting) setError('')

    socket.onmessage = (event) => {
      if (typeof event.data === 'string') {
        const metadata = JSON.parse(event.data)
        if (metadata.type === 'size') setStreamSize(metadata)
        if (metadata.type === 'controlSize') setControlSize(metadata)
        if (metadata.type === 'error') {
          scheduleReconnect(metadata.message || 'Thiết bị đã mất kết nối.')
          socket.close()
        }
        return
      }

      const packet = new Uint8Array(event.data)
      if (packet.length < 9) return
      const flags = packet[0]
      const payload = packet.subarray(9)
      if (flags & 1) {
        codecConfig = payload.slice()
        decoder.configure({ codec: getAvcCodec(codecConfig), optimizeForLatency: true })
        decoderReady = true
        return
      }
      if (!decoderReady) return

      const isKeyFrame = (flags & 2) !== 0
      if (decoder.decodeQueueSize > 2) awaitingKeyFrame = true
      if (awaitingKeyFrame) {
        if (!isKeyFrame) return

        decoder.reset()
        decoder.configure({ codec: getAvcCodec(codecConfig ?? payload), optimizeForLatency: true })
        decoderReady = true
        awaitingKeyFrame = false
      }

      let data = payload
      if (isKeyFrame && codecConfig) {
        data = new Uint8Array(codecConfig.length + payload.length)
        data.set(codecConfig)
        data.set(payload, codecConfig.length)
      }
      decoder.decode(
        new EncodedVideoChunk({
          type: isKeyFrame ? 'key' : 'delta',
          timestamp: Number(new DataView(packet.buffer, packet.byteOffset + 1, 8).getBigInt64(0)),
          data,
        }),
      )
    }
    socket.onerror = () => {
      scheduleReconnect('Không kết nối được với màn hình thiết bị.')
    }
    socket.onclose = () => scheduleReconnect('Thiết bị đã mất kết nối.')
    frameWatchdog = setInterval(() => {
      // scrcpy may legitimately stop producing frames while the screen is static.
      // After the first frame, socket close/error is the reliable disconnect signal.
      if (hasReceivedFrame || Date.now() - connectedAt < 15000) return
      scheduleReconnect('Không nhận được hình ảnh từ thiết bị.')
      socket.close()
    }, 2000)

    return () => {
      disposed = true
      if (reconnectTimer) clearTimeout(reconnectTimer)
      if (frameWatchdog) clearInterval(frameWatchdog)
      socket.close()
      if (decoder.state !== 'closed') decoder.close()
    }
  }, [enabled, options.maxFps, options.maxSize, retryKey, serial])

  return {
    canvasRef,
    streamSize,
    controlSize,
    state: enabled ? state : 'reconnecting',
    error: enabled ? error : 'Thiết bị đang offline. Đang chờ thiết bị kết nối lại...',
    retry,
    waitForNextFrame,
  }
}
