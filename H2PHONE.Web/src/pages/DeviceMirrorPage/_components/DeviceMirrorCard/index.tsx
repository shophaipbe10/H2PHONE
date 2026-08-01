import { MobileOutlined, ReloadOutlined } from '@ant-design/icons'
import { message, Spin } from 'antd'
import { useEffect, useRef } from 'react'
import ActionButton from '@/components/ActionButton'
import useDeviceMirror from '@/hooks/useDeviceMirror'
import { useRunDeviceCommandMutation } from '@/services/devices.service'
import type { DeviceMirrorActionKey, DeviceMirrorStreamOptions, MirrorControlPoint } from '@/types/deviceMirror.types'
import type { DeviceModelWithRealtime } from '@/types/devices.types'
import { axiosInstance } from '@/utils/axiosInstance'
import { getDeviceKey } from '@/utils/device'
import { notiError } from '@/utils/notiError'
import DeviceActionPanel from '../DeviceActionPanel'

type Props = {
  device: DeviceModelWithRealtime
  screenWidth: number
  streamOptions: DeviceMirrorStreamOptions
  active: boolean
  onActiveChange: (active: boolean) => void
  onOpenAdb: (serial: string) => void
}

export default function DeviceMirrorCard({ device, screenWidth, streamOptions, active, onActiveChange, onOpenAdb }: Props) {
  const serial = getDeviceKey(device)
  const pointerStart = useRef<MirrorControlPoint | null>(null)
  const tapTimer = useRef<ReturnType<typeof setTimeout> | null>(null)
  const { canvasRef, streamSize, controlSize, state, error, retry } = useDeviceMirror(serial, streamOptions)
  const [runCommand] = useRunDeviceCommandMutation()

  useEffect(
    () => () => {
      if (tapTimer.current) clearTimeout(tapTimer.current)
    },
    [],
  )

  const getPoint = (event: React.PointerEvent<HTMLCanvasElement>): MirrorControlPoint | null => {
    const rect = event.currentTarget.getBoundingClientRect()
    const sourceWidth = controlSize.width || event.currentTarget.width
    const sourceHeight = controlSize.height || event.currentTarget.height
    if (!sourceWidth || !sourceHeight || !rect.width || !rect.height) return null

    return {
      x: Math.max(0, Math.min(sourceWidth - 1, Math.round(((event.clientX - rect.left) * sourceWidth) / rect.width))),
      y: Math.max(0, Math.min(sourceHeight - 1, Math.round(((event.clientY - rect.top) * sourceHeight) / rect.height))),
      time: performance.now(),
    }
  }

  const control = (body: object) => axiosInstance.post(`/api/devices/${encodeURIComponent(serial)}/mirror/control`, body)

  const executeCommand = async (command: string, successMessage: string) => {
    try {
      await runCommand({ deviceId: serial, tool: 'adb', command }).unwrap()
      message.success(successMessage)
    } catch (commandError) {
      notiError(commandError, 'Không thể thực hiện thao tác')
    }
  }

  const handleAction = (key: DeviceMirrorActionKey) => {
    if (!active) return
    if (key === 'refresh') retry()
    else if (key === 'settings') void executeCommand('shell am start -a android.settings.SETTINGS', 'Đã mở cài đặt Android')
    else if (key === 'power') void executeCommand('shell input keyevent KEYCODE_POWER', 'Đã gửi lệnh bật / tắt màn hình')
    else if (key === 'rotate')
      void executeCommand(
        'shell settings put system accelerometer_rotation 0 && shell settings put system user_rotation 1',
        'Đã xoay màn hình',
      )
    else if (key === 'adb') onOpenAdb(serial)
    else if (key === 'reboot') void executeCommand('reboot', 'Đã gửi lệnh khởi động lại')
    else message.info('Chức năng này đang được hoàn thiện')
  }

  const handlePointerUp = (event: React.PointerEvent<HTMLCanvasElement>) => {
    const firstPoint = pointerStart.current
    const lastPoint = getPoint(event)
    pointerStart.current = null
    if (!active || !firstPoint || !lastPoint) return

    if (Math.hypot(lastPoint.x - firstPoint.x, lastPoint.y - firstPoint.y) < 12) {
      if (tapTimer.current) clearTimeout(tapTimer.current)
      tapTimer.current = setTimeout(() => {
        void control({ action: 'tap', x: lastPoint.x, y: lastPoint.y })
        tapTimer.current = null
      }, 240)
      return
    }

    void control({
      action: 'swipe',
      x: firstPoint.x,
      y: firstPoint.y,
      x2: lastPoint.x,
      y2: lastPoint.y,
      duration: Math.round(lastPoint.time - firstPoint.time),
    })
  }

  const deviceName = device.model || device.Model || serial

  return (
    <div className="relative" style={{ width: screenWidth + 6 }}>
      <article
        className={`relative w-full overflow-hidden rounded-[24px] border-[3px] bg-blue-50 transition-all duration-200 ${active ? 'z-30 border-[var(--theme-primary)] shadow-[0_16px_34px_rgba(37,99,235,0.34)] ring-1 ring-blue-300' : 'border-[#75BFFF] shadow-[0_6px_16px_rgba(37,99,235,0.22)]'}`}
      >
        <div className="relative mx-auto w-full overflow-hidden rounded-[20px] bg-slate-950" style={{ maxWidth: screenWidth }}>
          <div
            className="relative flex w-full items-center justify-center overflow-hidden bg-slate-950"
            style={{ aspectRatio: streamSize.width && streamSize.height ? `${streamSize.width} / ${streamSize.height}` : '9 / 16' }}
          >
            {state === 'connecting' && (
              <div className="flex flex-col items-center gap-3 text-sm text-slate-300">
                <Spin />
                <span>Đang mở màn hình thiết bị...</span>
              </div>
            )}
            {state === 'error' && (
              <div className="absolute inset-0 z-10 flex flex-col items-center justify-center gap-3 px-5 text-center text-sm text-white">
                <div className="flex h-12 w-12 items-center justify-center rounded-full bg-red-500/15 text-2xl text-red-400">
                  <MobileOutlined />
                </div>
                <div>
                  <p className="font-semibold">Không thể hiển thị màn hình</p>
                  <p className="mt-1 text-xs text-slate-400">{error}</p>
                </div>
                <ActionButton size="sm" icon={<ReloadOutlined />} onClick={retry}>
                  Thử lại
                </ActionButton>
              </div>
            )}
            <canvas
              ref={canvasRef}
              className={`absolute inset-0 h-full w-full touch-none ${active ? 'cursor-default' : 'cursor-pointer'}`}
              onPointerDown={(event) => {
                event.currentTarget.setPointerCapture(event.pointerId)
                pointerStart.current = getPoint(event)
              }}
              onPointerUp={handlePointerUp}
              onDoubleClick={(event) => {
                event.preventDefault()
                if (tapTimer.current) clearTimeout(tapTimer.current)
                tapTimer.current = null
                onActiveChange(true)
              }}
            />
            <div className="pointer-events-none absolute bottom-3 left-3 z-10 max-w-[70%] truncate text-[10px] font-semibold tracking-wide text-white/25">
              {deviceName} · {serial}
            </div>
          </div>
        </div>
      </article>

      {active && (
        <DeviceActionPanel
          deviceName={deviceName}
          onClose={() => onActiveChange(false)}
          onAction={handleAction}
          onNavigate={(keyCode) => void control({ action: 'key', keyCode })}
        />
      )}
    </div>
  )
}
