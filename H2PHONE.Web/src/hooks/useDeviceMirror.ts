import { useCallback, useEffect, useRef, useState } from 'react'
import type { DeviceMirrorStreamOptions, MirrorSize, MirrorState } from '@/types/deviceMirror.types'

const apiOrigin = import.meta.env.VITE_API_URL.replace(/\/$/, '')
const wsOrigin = apiOrigin.replace(/^http/, 'ws')

const getAvcCodec = (data: Uint8Array) => {
  for (let index = 0; index < data.length - 7; index += 1) {
    const isStartCode = data[index] === 0 && data[index + 1] === 0 && data[index + 2] === 0 && data[index + 3] === 1
    if (isStartCode && (data[index + 4] & 31) === 7) {
      return `avc1.${[data[index + 5], data[index + 6], data[index + 7]]
        .map((value) => value.toString(16).padStart(2, '0'))
        .join('')}`
    }
  }

  return 'avc1.42e01f'
}

export default function useDeviceMirror(serial: string, options: DeviceMirrorStreamOptions) {
  const canvasRef = useRef<HTMLCanvasElement>(null)
  const [streamSize, setStreamSize] = useState<MirrorSize>({ width: 0, height: 0 })
  const [controlSize, setControlSize] = useState<MirrorSize>({ width: 0, height: 0 })
  const [state, setState] = useState<MirrorState>('connecting')
  const [error, setError] = useState('')
  const [retryKey, setRetryKey] = useState(0)

  const retry = useCallback(() => setRetryKey((value) => value + 1), [])

  useEffect(() => {
    let codecConfig: Uint8Array | undefined
    let decoderReady = false
    const decoder = new VideoDecoder({
      output(frame) {
        const canvas = canvasRef.current
        if (canvas) {
          canvas.width = frame.displayWidth
          canvas.height = frame.displayHeight
          canvas.getContext('2d')?.drawImage(frame, 0, 0)
        }
        frame.close()
        setState('online')
      },
      error(decoderError) {
        setError(decoderError.message)
        setState('error')
      },
    })
    const query = new URLSearchParams({ maxSize: String(options.maxSize), maxFps: String(options.maxFps) })
    const socket = new WebSocket(`${wsOrigin}/ws/devices/${encodeURIComponent(serial)}/mirror?${query}`)
    socket.binaryType = 'arraybuffer'
    setState('connecting')
    setError('')

    socket.onmessage = (event) => {
      if (typeof event.data === 'string') {
        const metadata = JSON.parse(event.data)
        if (metadata.type === 'size') setStreamSize(metadata)
        if (metadata.type === 'controlSize') setControlSize(metadata)
        if (metadata.type === 'error') {
          setError(metadata.message)
          setState('error')
        }
        return
      }

      const packet = new Uint8Array(event.data)
      const flags = packet[0]
      const payload = packet.subarray(9)
      if (flags & 1) {
        codecConfig = payload.slice()
        decoder.configure({ codec: getAvcCodec(codecConfig), optimizeForLatency: true })
        decoderReady = true
        return
      }
      if (!decoderReady || decoder.decodeQueueSize > 2) return

      const isKeyFrame = (flags & 2) !== 0
      let data = payload
      if (isKeyFrame && codecConfig) {
        data = new Uint8Array(codecConfig.length + payload.length)
        data.set(codecConfig)
        data.set(payload, codecConfig.length)
      }
      decoder.decode(new EncodedVideoChunk({
        type: isKeyFrame ? 'key' : 'delta',
        timestamp: Number(new DataView(packet.buffer, packet.byteOffset + 1, 8).getBigInt64(0)),
        data,
      }))
    }
    socket.onerror = () => {
      setError('Không kết nối được WebSocket.')
      setState('error')
    }

    return () => {
      socket.close()
      if (decoder.state !== 'closed') decoder.close()
    }
  }, [options.maxFps, options.maxSize, retryKey, serial])

  return { canvasRef, streamSize, controlSize, state, error, retry }
}
