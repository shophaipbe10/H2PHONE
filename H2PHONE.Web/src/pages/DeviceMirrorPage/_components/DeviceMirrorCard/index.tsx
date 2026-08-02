import { message, Spin } from 'antd'
import { useEffect, useRef } from 'react'
import { MdOutlinePhoneIphone } from 'react-icons/md'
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
  order: number
  screenWidth: number
  labelOpacity: number
  labelColor: string
  deviceCodeVisible: boolean
  deviceIdVisible: boolean
  streamOptions: DeviceMirrorStreamOptions
  active: boolean
  onActiveChange: (active: boolean) => void
  onOpenAdb: (serial: string) => void
}

export default function DeviceMirrorCard({
  device,
  order,
  screenWidth,
  labelOpacity,
  labelColor,
  deviceCodeVisible,
  deviceIdVisible,
  streamOptions,
  active,
  onActiveChange,
  onOpenAdb,
}: Props) {
  const serial = getDeviceKey(device)
  const pointerStart = useRef<MirrorControlPoint | null>(null)
  const tapTimer = useRef<ReturnType<typeof setTimeout> | null>(null)
  const keyboardQueue = useRef<Promise<void>>(Promise.resolve())
  const { canvasRef, streamSize, controlSize, state, error, retry } = useDeviceMirror(serial, streamOptions)
  const [runCommand] = useRunDeviceCommandMutation()
  const deviceOnline = device.deviceStatus?.trim().toLowerCase() === 'online'
  const previousDeviceOnline = useRef(deviceOnline)

  useEffect(() => {
    if (deviceOnline && !previousDeviceOnline.current) retry()
    previousDeviceOnline.current = deviceOnline
  }, [deviceOnline, retry])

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

  const enqueueControl = (body: object) => {
    keyboardQueue.current = keyboardQueue.current
      .catch(() => undefined)
      .then(() => control(body))
      .then(() => undefined)
  }

  const handleKeyDown = (event: React.KeyboardEvent<HTMLCanvasElement>) => {
    if (!active || event.nativeEvent.isComposing || event.ctrlKey || event.metaKey || event.altKey) return

    const keyCodes: Record<string, string> = {
      Enter: 'KEYCODE_ENTER',
      Backspace: 'KEYCODE_DEL',
      Delete: 'KEYCODE_FORWARD_DEL',
      Tab: 'KEYCODE_TAB',
      Escape: 'KEYCODE_ESCAPE',
      ' ': 'KEYCODE_SPACE',
      ArrowUp: 'KEYCODE_DPAD_UP',
      ArrowDown: 'KEYCODE_DPAD_DOWN',
      ArrowLeft: 'KEYCODE_DPAD_LEFT',
      ArrowRight: 'KEYCODE_DPAD_RIGHT',
    }

    const keyCode = keyCodes[event.key]
    if (keyCode) {
      event.preventDefault()
      enqueueControl({ action: 'key', keyCode })
      return
    }

    if (event.key.length === 1) {
      event.preventDefault()
      enqueueControl({ action: 'text', text: event.key })
    }
  }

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
  const screenAspectRatio = streamSize.width && streamSize.height ? `${streamSize.width} / ${streamSize.height}` : '776 / 1600'

  return (
    <div className="relative" style={{ width: screenWidth + 6 }}>
      <article
        className={`relative w-full overflow-hidden rounded-[24px] border-[4px] bg-blue-50 transition-all duration-200 ${active ? 'z-30 border-[var(--theme-primary)] shadow-[0_16px_34px_rgba(37,99,235,0.34)] ring-1 ring-blue-300' : 'border-[#75BFFF] shadow-[0_6px_16px_rgba(37,99,235,0.22)]'}`}
      >
        <div className="relative mx-auto w-full overflow-hidden rounded-[20px] bg-slate-950" style={{ maxWidth: screenWidth }}>
          <div
            className="relative flex w-full items-center justify-center overflow-hidden bg-slate-950"
            style={{ aspectRatio: screenAspectRatio }}
          >
            {state === 'connecting' && (
              <div className="flex flex-col items-center gap-3 text-sm text-slate-300">
                <Spin />
                <span>Đang mở màn hình thiết bị...</span>
              </div>
            )}
            {(state === 'reconnecting' || state === 'error') && (
              <div className="absolute inset-0 z-20 flex flex-col items-center justify-center gap-3 bg-slate-950/95 px-5 text-center text-sm text-white backdrop-blur-[1px]">
                <div className="flex h-12 w-12 items-center justify-center rounded-full bg-red-500/15 text-2xl text-red-400">
                  <MdOutlinePhoneIphone />
                </div>
                <div>
                  <p className="font-semibold">Mất kết nối</p>
                  <p className="mt-1 text-xs text-slate-400">{error}</p>
                  <p className="mt-2 text-xs font-medium text-blue-300">Đang tự động kết nối lại...</p>
                </div>
              </div>
            )}
            <canvas
              ref={canvasRef}
              tabIndex={active ? 0 : -1}
              aria-label={active ? `Màn hình ${deviceName}, có thể nhập bằng bàn phím` : `Màn hình ${deviceName}`}
              className={`absolute inset-0 h-full w-full touch-none focus:outline-none ${active ? 'cursor-default' : 'cursor-pointer'}`}
              onPointerDown={(event) => {
                if (active) event.currentTarget.focus()
                event.currentTarget.setPointerCapture(event.pointerId)
                pointerStart.current = getPoint(event)
              }}
              onPointerUp={handlePointerUp}
              onKeyDown={handleKeyDown}
              onDoubleClick={(event) => {
                event.preventDefault()
                if (tapTimer.current) clearTimeout(tapTimer.current)
                tapTimer.current = null
                onActiveChange(true)
                event.currentTarget.focus()
              }}
            />
            {(deviceCodeVisible || deviceIdVisible) && (
              <div
                className="pointer-events-none absolute left-1/2 top-[7%] z-10 w-[90%] -translate-x-1/2 select-none text-center font-bold leading-tight tracking-wide"
                style={{ color: labelColor, opacity: labelOpacity, textShadow: `0 1px 5px ${labelColor}` }}
              >
                {deviceCodeVisible && (
                  <div>
                    <div style={{ fontSize: Math.max(22, screenWidth * 0.12) }}>{String(order).padStart(2, '0')}</div>
                    <div className="mt-1 truncate" style={{ fontSize: Math.max(16, screenWidth * 0.075) }}>
                      {deviceName}
                    </div>
                  </div>
                )}
                {deviceIdVisible && (
                  <div className="mt-1 truncate font-semibold" style={{ fontSize: Math.max(10, screenWidth * 0.04) }}>
                    {serial}
                  </div>
                )}
              </div>
            )}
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
