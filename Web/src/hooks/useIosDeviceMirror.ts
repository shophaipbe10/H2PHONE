import { useCallback, useEffect, useRef, useState } from 'react'

const apiOrigin = import.meta.env.VITE_API_URL.replace(/\/$/, '')
const wsOrigin = apiOrigin.replace(/^http/, 'ws')

export interface IosStreamOptions {
  fps: number
}

export type MirrorState = 'connecting' | 'online' | 'reconnecting' | 'error'

export interface MirrorSize {
  width: number
  height: number
}

const getAvcCodec = (data: Uint8Array) => {
  for (let index = 0; index < data.length - 7; index += 1) {
    const isStartCode = data[index] === 0 && data[index + 1] === 0 && data[index + 2] === 0 && data[index + 3] === 1
    if (isStartCode && (data[index + 4] & 31) === 7) {
      return `avc1.${[data[index + 5], data[index + 6], data[index + 7]].map((value) => value.toString(16).padStart(2, '0')).join('')}`
    }
  }
  return 'avc1.42e01f'
}

export default function useIosDeviceMirror(connectionId: string, options: IosStreamOptions, enabled = true) {
  const canvasRef = useRef<HTMLCanvasElement>(null)
  const [streamSize, setStreamSize] = useState<MirrorSize>({ width: 0, height: 0 })
  const [state, setState] = useState<MirrorState>('connecting')
  const [error, setError] = useState('')
  const [retryKey, setRetryKey] = useState(0)
  const reconnectAttemptRef = useRef(0)

  const retry = useCallback(() => {
    reconnectAttemptRef.current = 0
    setRetryKey((value) => value + 1)
  }, [])

  useEffect(() => {
    if (!enabled) return

    let disposed = false
    let reconnectTimer: ReturnType<typeof setTimeout> | undefined
    let frameWatchdog: ReturnType<typeof setInterval> | undefined
    const connectedAt = Date.now()
    let hasReceivedFrame = false
    let codecConfig: Uint8Array | undefined
    let decoderReady = false
    let terminalError = false
    let renderingContext: CanvasRenderingContext2D | null = null
    let frameTimestamp = 0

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

    if (!('VideoDecoder' in window)) {
      const unsupportedTimer = setTimeout(() => {
        setState('error')
        setError('Trình duyệt này không hỗ trợ WebCodecs để phát H.264.')
      }, 0)
      return () => clearTimeout(unsupportedTimer)
    }

    const decoder = new VideoDecoder({
      output(frame) {
        const isFirstFrame = !hasReceivedFrame
        hasReceivedFrame = true
        const canvas = canvasRef.current
        if (canvas) {
          if (canvas.width !== frame.displayWidth) {
            canvas.width = frame.displayWidth
            setStreamSize({ width: frame.displayWidth, height: frame.displayHeight })
          }
          if (canvas.height !== frame.displayHeight) {
            canvas.height = frame.displayHeight
            setStreamSize({ width: frame.displayWidth, height: frame.displayHeight })
          }
          renderingContext ??= canvas.getContext('2d')
          renderingContext?.drawImage(frame, 0, 0)
        }
        frame.close()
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

    const query = new URLSearchParams({ fps: String(options.fps) })
    const socket = new WebSocket(`${wsOrigin}/ws/ios/${encodeURIComponent(connectionId)}/mirror?${query}`)
    socket.binaryType = 'arraybuffer'
    const isReconnecting = reconnectAttemptRef.current > 0
    setState(isReconnecting ? 'reconnecting' : 'connecting')
    if (!isReconnecting) setError('')

    socket.onmessage = (event) => {
      if (typeof event.data === 'string') {
        terminalError = true
        try {
          const response = JSON.parse(event.data) as { message?: string }
          setError(response.message || 'iOS từ chối luồng màn hình.')
        } catch {
          setError(event.data || 'iOS từ chối luồng màn hình.')
        }
        setState('error')
        socket.close()
        return
      }
      if (!(event.data instanceof ArrayBuffer)) return

      const payload = new Uint8Array(event.data)
      if (payload.length === 0) return

      // Check if this is a keyframe (IDR/SPS/PPS)
      let isKeyFrame = false
      for (let i = 0; i < payload.length - 4; i += 1) {
        if (payload[i] === 0 && payload[i + 1] === 0 && payload[i + 2] === 0 && payload[i + 3] === 1) {
          const nalType = payload[i + 4] & 0x1f
          if (nalType === 5 || nalType === 7 || nalType === 8) {
            isKeyFrame = true
            break
          }
        }
      }

      // The Agent sends Annex-B access units with SPS/PPS on keyframes.
      if (isKeyFrame && !decoderReady) {
        codecConfig = payload.slice()
        decoder.configure({ codec: getAvcCodec(codecConfig), optimizeForLatency: true })
        decoderReady = true
      }

      if (!decoderReady || decoder.decodeQueueSize > 2) return

      frameTimestamp += Math.round(1_000_000 / options.fps)
      decoder.decode(
        new EncodedVideoChunk({
          type: isKeyFrame ? 'key' : 'delta',
          timestamp: frameTimestamp,
          data: payload,
        }),
      )
    }

    socket.onerror = () => {
      scheduleReconnect('Không kết nối được với màn hình iOS.')
    }

    socket.onclose = () => {
      if (terminalError) return
      scheduleReconnect('iOS đã mất kết nối.')
    }

    frameWatchdog = setInterval(() => {
      if (hasReceivedFrame || Date.now() - connectedAt < 15000) return
      scheduleReconnect('Không nhận được hình ảnh từ iOS.')
      socket.close()
    }, 2000)

    return () => {
      disposed = true
      if (reconnectTimer) clearTimeout(reconnectTimer)
      if (frameWatchdog) clearInterval(frameWatchdog)
      socket.close()
      if (decoder.state !== 'closed') decoder.close()
    }
  }, [connectionId, enabled, options.fps, retryKey])

  return {
    canvasRef,
    streamSize,
    state: enabled ? state : 'reconnecting',
    error: enabled ? error : 'iOS đang offline. Đang chờ thiết bị kết nối lại...',
    retry,
  }
}
