import { AppleOutlined } from '@ant-design/icons'
import { memo, useRef, useState, type PointerEvent } from 'react'
import Badge from '@/components/Badge'
import useIosDeviceMirror from '@/hooks/useIosDeviceMirror'
import { useCallIosMutation } from '@/services/ios.service'
import type { IosConnection } from '@/types/ios.type'

type Props = {
  connection: IosConnection
  fps: number
}

function IosDeviceMirrorCard({ connection, fps }: Props) {
  const [rotation, setRotation] = useState<0 | 1 | 2 | 3>(0)
  const [controlError, setControlError] = useState('')
  const pointerStart = useRef<{ x: number; y: number; time: number } | undefined>(undefined)
  const { canvasRef, streamSize, state, error } = useIosDeviceMirror(connection.id, { fps }, true)
  const [callIos] = useCallIosMutation()

  const [rotatedWidth, rotatedHeight] =
    rotation === 1 || rotation === 3 ? [streamSize.height, streamSize.width] : [streamSize.width, streamSize.height]

  const statusColor = state === 'online' ? 'success' : state === 'connecting' ? 'warning' : 'error'
  const statusText = state === 'online' ? 'Online' : state === 'connecting' ? 'Đang kết nối' : state === 'reconnecting' ? 'Mất kết nối' : 'Lỗi'

  const normalizedPoint = (event: PointerEvent<HTMLDivElement>) => {
    const rect = event.currentTarget.getBoundingClientRect()
    const x = Math.max(0, Math.min(1, (event.clientX - rect.left) / rect.width))
    const y = Math.max(0, Math.min(1, (event.clientY - rect.top) / rect.height))
    if (rotation === 1) return { x: y, y: 1 - x }
    if (rotation === 2) return { x: 1 - x, y: 1 - y }
    if (rotation === 3) return { x: 1 - y, y: x }
    return { x, y }
  }

  const sendControl = async (params: Record<string, unknown>) => {
    try {
      setControlError('')
      await callIos({ id: connection.id, method: 'screen.control', params }).unwrap()
    } catch (requestError) {
      const candidate = requestError as { data?: { message?: string; error?: { message?: string } } }
      setControlError(candidate.data?.error?.message || candidate.data?.message || 'Thiết bị chưa hỗ trợ điều khiển cảm ứng.')
    }
  }

  return (
    <div className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <div className="flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-2">
          <AppleOutlined className="text-lg text-blue-500" />
          <div className="min-w-0">
            <strong className="block truncate text-[var(--text-primary)]">{connection.deviceName}</strong>
            <span className="block truncate text-xs text-[var(--text-tertiary)]">{connection.udid}</span>
          </div>
        </div>
        <div className="flex items-center gap-2">
          <Badge tone={statusColor}>{statusText}</Badge>
          <Badge tone="blue">{fps} FPS</Badge>
        </div>
      </div>

      <div
        className="relative flex aspect-[9/16] w-full touch-none items-center justify-center overflow-hidden rounded-xl bg-slate-900"
        onPointerDown={(event) => {
          if (state !== 'online') return
          event.currentTarget.setPointerCapture(event.pointerId)
          pointerStart.current = { ...normalizedPoint(event), time: performance.now() }
        }}
        onPointerUp={(event) => {
          const start = pointerStart.current
          pointerStart.current = undefined
          if (!start || state !== 'online') return
          const end = normalizedPoint(event)
          const distance = Math.hypot(end.x - start.x, end.y - start.y)
          if (distance < 0.015) void sendControl({ action: 'tap', x: end.x, y: end.y })
          else void sendControl({ action: 'swipe', startX: start.x, startY: start.y, endX: end.x, endY: end.y, duration: Math.max(0.1, (performance.now() - start.time) / 1000) })
        }}
        onPointerCancel={() => { pointerStart.current = undefined }}
      >
        <canvas
          ref={canvasRef}
          className="absolute inset-0 h-full w-full object-contain"
          style={{
            transform: `rotate(${rotation * 90}deg)`,
            width: rotation === 1 || rotation === 3 ? `${(rotatedWidth / rotatedHeight) * 100}%` : '100%',
            height: rotation === 1 || rotation === 3 ? `${(rotatedHeight / rotatedWidth) * 100}%` : '100%',
          }}
        />
        {state !== 'online' && (
          <div className="absolute inset-0 flex flex-col items-center justify-center gap-2 bg-slate-900/80">
            <span className="text-sm text-white">{error || statusText}</span>
          </div>
        )}
      </div>

      {controlError && <p className="m-0 text-xs text-red-600">{controlError}</p>}

      <div className="flex items-center gap-2 text-xs text-[var(--text-tertiary)]">
        {rotatedWidth > 0 && rotatedHeight > 0 && (
          <span>
            {rotatedWidth} × {rotatedHeight}
          </span>
        )}
        <button
          type="button"
          className="ml-auto rounded bg-slate-100 px-3 py-1 text-xs hover:bg-slate-200"
          onClick={() => setRotation((r) => ((r + 1) % 4) as 0 | 1 | 2 | 3)}
        >
          Xoay màn hình
        </button>
      </div>
    </div>
  )
}

export default memo(IosDeviceMirrorCard)
