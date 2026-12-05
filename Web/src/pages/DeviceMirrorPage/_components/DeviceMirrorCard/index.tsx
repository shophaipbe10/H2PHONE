import { message, Spin } from 'antd'
import { memo, useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'
import { IMAGES } from '@/constants/IMAGES'
import useDeviceMirror from '@/hooks/useDeviceMirror'
import { useInstallDeviceApkMutation, useRunDeviceCommandMutation } from '@/services/devices.service'
import type { DeviceMirrorActionKey, DeviceMirrorStreamOptions, MirrorControlPoint } from '@/types/deviceMirror.types'
import { axiosInstance } from '@/utils/axiosInstance'
import { notiError } from '@/utils/notiError'
import { DEVICE_SCREEN_POWER_TOGGLED_EVENT, type DeviceScreenPowerEventDetail } from '@/utils/deviceScreenPowerEvent'
import DeviceActionPanel from '../DeviceActionPanel'

type Props = {
  serial: string
  deviceName: string
  deviceStatus?: string
  deviceStatusCode?: number
  order: number
  screenWidth: number
  labelOpacity: number
  labelColor: string
  deviceCodeVisible: boolean
  deviceIdVisible: boolean
  runningCodeVisible: boolean
  runningCode?: string
  streamOptions: DeviceMirrorStreamOptions
  active: boolean
  selected: boolean
  onActiveChange: (serial: string, active: boolean) => void
  onOpenAdb: (serial: string) => void
  onOpenWorkflow: (serial: string) => void
  onDelete: () => void
}

const activeStreamOptions: DeviceMirrorStreamOptions = { maxSize: 1080, maxFps: 30 }

function DeviceMirrorCard({
  serial,
  deviceName,
  deviceStatus,
  deviceStatusCode,
  order,
  screenWidth,
  labelOpacity,
  labelColor,
  deviceCodeVisible,
  deviceIdVisible,
  runningCodeVisible,
  runningCode,
  streamOptions,
  active,
  selected,
  onActiveChange,
  onOpenAdb,
  onOpenWorkflow,
  onDelete,
}: Props) {
  const pointerStart = useRef<MirrorControlPoint | null>(null)
  const tapTimer = useRef<ReturnType<typeof setTimeout> | null>(null)
  const keyboardQueue = useRef<Promise<void>>(Promise.resolve())
  const keyboardInputRef = useRef<HTMLTextAreaElement | null>(null)
  const keyboardValueRef = useRef('')
  const apkInputRef = useRef<HTMLInputElement | null>(null)
  const cardRef = useRef<HTMLDivElement | null>(null)
  const [panelPlacement, setPanelPlacement] = useState<'left' | 'right'>('right')
  const initialScreenWakeSentRef = useRef(false)
  const [screenPowerOff, setScreenPowerOff] = useState(false)
  const [screenTurningOn, setScreenTurningOn] = useState(false)
  const [rotation, setRotation] = useState<0 | 1 | 2 | 3>(0)
  const realtimeStatus = deviceStatus?.trim().toLowerCase()
  const mirrorEnabled = realtimeStatus ? realtimeStatus === 'online' : deviceStatusCode === 0
  const { canvasRef, streamSize, controlSize, state, retry } = useDeviceMirror(
    serial,
    active ? activeStreamOptions : streamOptions,
    mirrorEnabled,
  )
  const [runCommand] = useRunDeviceCommandMutation()
  const [installApk, { isLoading: isInstallingApk }] = useInstallDeviceApkMutation()

  useEffect(() => {
    if (!mirrorEnabled || initialScreenWakeSentRef.current) return

    initialScreenWakeSentRef.current = true
    let cancelled = false
    const wakeScreenOnFirstOpen = async () => {
      try {
        await runCommand({ deviceId: serial, command: 'shell input keyevent KEYCODE_WAKEUP' }).unwrap()
        if (!cancelled) {
          setScreenPowerOff(false)
          setScreenTurningOn(false)
        }
      } catch {
        // Thiết bị có thể chưa sẵn sàng đúng lúc giao diện mirror vừa mở.
      }
    }

    void wakeScreenOnFirstOpen()
    return () => {
      cancelled = true
    }
  }, [mirrorEnabled, runCommand, serial])

  useEffect(
    () => () => {
      if (tapTimer.current) clearTimeout(tapTimer.current)
    },
    [],
  )

  const getPoint = (event: { currentTarget: HTMLCanvasElement; clientX: number; clientY: number }): MirrorControlPoint | null => {
    const rect = event.currentTarget.getBoundingClientRect()
    const sourceWidth = controlSize.width || event.currentTarget.width
    const sourceHeight = controlSize.height || event.currentTarget.height
    if (!sourceWidth || !sourceHeight || !rect.width || !rect.height) return null

    const visualX = (event.clientX - rect.left) / rect.width
    const visualY = (event.clientY - rect.top) / rect.height
    const normalizedPoint =
      rotation === 1
        ? { x: visualY, y: 1 - visualX }
        : rotation === 2
          ? { x: 1 - visualX, y: 1 - visualY }
          : rotation === 3
            ? { x: 1 - visualY, y: visualX }
            : { x: visualX, y: visualY }

    return {
      x: Math.max(0, Math.min(sourceWidth - 1, Math.round(normalizedPoint.x * sourceWidth))),
      y: Math.max(0, Math.min(sourceHeight - 1, Math.round(normalizedPoint.y * sourceHeight))),
      time: performance.now(),
    }
  }

  const control = useCallback(
    (body: object) => axiosInstance.post(`/api/devices/${encodeURIComponent(serial)}/mirror/control`, body),
    [serial],
  )

  useEffect(() => {
    const handleScreenPowerToggled = (event: Event) => {
      const detail = (event as CustomEvent<DeviceScreenPowerEventDetail>).detail
      if (detail.deviceId !== serial) return
      setScreenTurningOn(false)
      setScreenPowerOff((current) => (detail.action === 'toggle' ? !current : detail.action === 'off'))
    }

    window.addEventListener(DEVICE_SCREEN_POWER_TOGGLED_EVENT, handleScreenPowerToggled)
    return () => window.removeEventListener(DEVICE_SCREEN_POWER_TOGGLED_EVENT, handleScreenPowerToggled)
  }, [serial])

  const enqueueControl = useCallback(
    (body: object) => {
      keyboardQueue.current = keyboardQueue.current
        .catch(() => undefined)
        .then(() => control(body))
        .then(() => undefined)
    },
    [control],
  )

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
      enqueueControl({ action: /^[a-z]$/i.test(event.key) ? 'typing_key' : 'text', text: event.key })
    }
  }

  useEffect(() => {
    if (!active) return

    const handlePaste = (event: ClipboardEvent) => {
      const target = event.target
      if (
        target instanceof HTMLInputElement ||
        target instanceof HTMLTextAreaElement ||
        (target instanceof HTMLElement && target.isContentEditable)
      ) {
        return
      }

      const pastedText = event.clipboardData?.getData('text').replace(/\r?\n/g, ' ')
      if (!pastedText) return

      event.preventDefault()
      const characters = Array.from(pastedText)
      for (let index = 0; index < characters.length; index += 32) {
        enqueueControl({ action: 'text', text: characters.slice(index, index + 32).join('') })
      }
    }

    window.addEventListener('paste', handlePaste)
    return () => window.removeEventListener('paste', handlePaste)
  }, [active, enqueueControl])

  const executeCommand = async (command: string, successMessage: string) => {
    try {
      await runCommand({ deviceId: serial, command }).unwrap()
      message.success(successMessage)
    } catch (commandError) {
      notiError(commandError, 'Không thể thực hiện thao tác')
    }
  }

  const toggleScreenPower = async () => {
    const nextPowerOff = !screenPowerOff
    setScreenPowerOff(nextPowerOff)
    setScreenTurningOn(!nextPowerOff)

    try {
      await runCommand({ deviceId: serial, command: 'shell input keyevent KEYCODE_POWER' }).unwrap()
      setScreenTurningOn(false)
      message.success(nextPowerOff ? 'Đã tắt màn hình' : 'Đã bật màn hình')
    } catch (error) {
      setScreenPowerOff(!nextPowerOff)
      setScreenTurningOn(false)
      notiError(error, 'Không thể bật / tắt màn hình')
    }
  }

  const handleKeyboardInput = (nextValue: string) => {
    const previousValue = keyboardValueRef.current
    let commonPrefixLength = 0
    while (
      commonPrefixLength < previousValue.length &&
      commonPrefixLength < nextValue.length &&
      previousValue[commonPrefixLength] === nextValue[commonPrefixLength]
    ) {
      commonPrefixLength += 1
    }

    const removedText = Array.from(previousValue.slice(commonPrefixLength))
    const insertedText = nextValue.slice(commonPrefixLength)
    for (let index = 0; index < removedText.length; index += 1) {
      enqueueControl({ action: 'key', keyCode: 'KEYCODE_DEL' })
    }
    if (insertedText) enqueueControl({ action: 'text', text: insertedText })
    keyboardValueRef.current = nextValue
  }

  const handleHiddenKeyboardKeyDown = (event: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (event.nativeEvent.isComposing || event.ctrlKey || event.metaKey || event.altKey) return
    const keyCodes: Record<string, string> = {
      Enter: 'KEYCODE_ENTER',
      Delete: 'KEYCODE_FORWARD_DEL',
      Tab: 'KEYCODE_TAB',
      Escape: 'KEYCODE_ESCAPE',
      ArrowUp: 'KEYCODE_DPAD_UP',
      ArrowDown: 'KEYCODE_DPAD_DOWN',
      ArrowLeft: 'KEYCODE_DPAD_LEFT',
      ArrowRight: 'KEYCODE_DPAD_RIGHT',
    }
    const keyCode = keyCodes[event.key]
    if (!keyCode) return
    event.preventDefault()
    enqueueControl({ action: 'key', keyCode })
  }

  const handleAction = (key: DeviceMirrorActionKey) => {
    if (!active) return
    if (key === 'refresh') retry()
    else if (key === 'install') apkInputRef.current?.click()
    else if (key === 'settings') void executeCommand('shell am start -a android.settings.SETTINGS', 'Đã mở cài đặt Android')
    else if (key === 'wifi-settings') void executeCommand('shell am start -a android.settings.WIFI_SETTINGS', 'Đã mở cài đặt Wi-Fi')
    else if (key === 'power') void toggleScreenPower()
    else if (key === 'rotate') setRotation((value) => ((value + 1) % 4) as 0 | 1 | 2 | 3)
    else if (key === 'adb') onOpenAdb(serial)
    else if (key === 'workflow') onOpenWorkflow(serial)
    else if (key === 'reboot') void executeCommand('reboot', 'Đã gửi lệnh khởi động lại')
    else if (key === 'delete') onDelete()
    else message.info('Chức năng này đang được hoàn thiện')
  }

  const handlePointerUp = (event: React.PointerEvent<HTMLCanvasElement>) => {
    const firstPoint = pointerStart.current
    const lastPoint = getPoint(event)
    pointerStart.current = null
    if (!active || !firstPoint || !lastPoint) return

    if (Math.hypot(lastPoint.x - firstPoint.x, lastPoint.y - firstPoint.y) < 12) {
      const holdDuration = Math.round(lastPoint.time - firstPoint.time)
      if (holdDuration >= 500) {
        if (tapTimer.current) clearTimeout(tapTimer.current)
        tapTimer.current = null
        void control({
          action: 'swipe',
          x: firstPoint.x,
          y: firstPoint.y,
          x2: firstPoint.x,
          y2: firstPoint.y,
          duration: Math.min(holdDuration, 5000),
        })
        return
      }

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

  const handleApkSelected = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return

    if (!file.name.toLowerCase().endsWith('.apk')) {
      message.warning('Vui lòng chọn đúng file APK')
      return
    }

    const messageKey = `install-apk-${serial}`
    message.loading({ key: messageKey, content: `Đang cài ${file.name}...`, duration: 0 })
    try {
      await installApk({ deviceId: serial, file }).unwrap()
      message.success({ key: messageKey, content: `Đã cài đặt ${file.name} thành công` })
    } catch (error) {
      message.destroy(messageKey)
      notiError(error, 'Cài đặt APK thất bại')
    }
  }

  const sourceWidth = streamSize.width || 776
  const sourceHeight = streamSize.height || 1600
  const isSideways = rotation % 2 === 1
  const cardWidth = isSideways ? (screenWidth * sourceHeight) / sourceWidth : screenWidth
  useLayoutEffect(() => {
    if (!active) return
    const card = cardRef.current
    if (!card) return
    const updatePlacement = () => {
      const bounds = card.getBoundingClientRect()
      const containerRight = card.closest('section')?.getBoundingClientRect().right ?? window.innerWidth
      setPanelPlacement(bounds.left + Math.max(bounds.width, cardWidth + 6) + 14 + 190 > Math.min(containerRight, window.innerWidth) ? 'left' : 'right')
    }
    updatePlacement()
    window.addEventListener('resize', updatePlacement)
    return () => window.removeEventListener('resize', updatePlacement)
  }, [active, cardWidth])
  const screenAspectRatio = isSideways ? `${sourceHeight} / ${sourceWidth}` : `${sourceWidth} / ${sourceHeight}`
  const canvasStyle = isSideways
    ? {
        left: '50%',
        top: '50%',
        width: `${(sourceWidth / sourceHeight) * 100}%`,
        height: `${(sourceHeight / sourceWidth) * 100}%`,
        transform: `translate(-50%, -50%) rotate(${rotation * 90}deg)`,
      }
    : { transform: `rotate(${rotation * 90}deg)` }

  return (
    <div ref={cardRef} className="relative" style={{ width: screenWidth + 6 }}>
      <article
        className={`relative w-full overflow-hidden rounded-[24px] border-[4px] bg-blue-50 transition-all duration-200 ${active ? 'z-30 border-[var(--theme-primary)] shadow-[0_16px_34px_rgba(37,99,235,0.34)] ring-1 ring-blue-300' : selected ? 'border-blue-600 shadow-[0_10px_26px_rgba(37,99,235,0.32)] ring-4 ring-blue-200' : 'border-[#75BFFF] shadow-[0_6px_16px_rgba(37,99,235,0.22)]'}`}
        style={{ width: cardWidth + 6 }}
        onDoubleClick={() => onActiveChange(serial, true)}
      >
        <div className="relative mx-auto w-full overflow-hidden rounded-[20px] bg-slate-950" style={{ maxWidth: cardWidth }}>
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
              <div className="pointer-events-none absolute inset-0 z-20 flex flex-col items-center justify-center gap-4 overflow-hidden bg-white p-5 text-center">
                <img src={IMAGES.logo} alt="" aria-hidden="true" className="max-h-[70%] w-full object-contain" />
                <p className="text-center text-base font-semibold text-[var(--theme-primary)]">Đang tự động kết nối lại...</p>
              </div>
            )}
            {(screenPowerOff || screenTurningOn) && (
              <div className="pointer-events-none absolute inset-0 z-30 flex flex-col items-center justify-center gap-4 overflow-hidden bg-white p-5">
                <img src={IMAGES.logo} alt="" aria-hidden="true" className="max-h-[70%] w-full object-contain" />
                <p className="text-center text-base font-semibold text-[var(--theme-primary)]">
                  {screenTurningOn ? 'Đang bật màn hình...' : 'Màn hình đã tắt'}
                </p>
              </div>
            )}
            <canvas
              ref={canvasRef}
              tabIndex={active ? 0 : -1}
              aria-label={active ? `Màn hình ${deviceName}, có thể nhập bằng bàn phím` : `Màn hình ${deviceName}`}
              className={`absolute inset-0 h-full w-full touch-none focus:outline-none ${active ? 'cursor-default' : 'cursor-pointer'}`}
              style={canvasStyle}
              onPointerDown={(event) => {
                if (active) keyboardInputRef.current?.focus({ preventScroll: true })
                event.currentTarget.setPointerCapture(event.pointerId)
                pointerStart.current = getPoint(event)
              }}
              onPointerUp={handlePointerUp}
              onPointerCancel={() => {
                pointerStart.current = null
              }}
              onContextMenu={(event) => event.preventDefault()}
              onKeyDown={handleKeyDown}
              onDoubleClick={(event) => {
                event.preventDefault()
                if (tapTimer.current) clearTimeout(tapTimer.current)
                tapTimer.current = null
                onActiveChange(serial, true)
                keyboardInputRef.current?.focus({ preventScroll: true })
                const point = getPoint(event)
                if (point) {
                  void control({ action: 'double_tap', x: point.x, y: point.y })
                }
              }}
            />
            {(deviceCodeVisible || deviceIdVisible || (runningCodeVisible && runningCode)) && (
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
                  <div className="mt-1 truncate font-semibold" style={{ fontSize: Math.max(12, screenWidth * 0.045) }}>
                    {serial}
                  </div>
                )}
                {runningCodeVisible && runningCode && (
                  <div className="mt-1 truncate font-semibold" style={{ fontSize: Math.max(12, screenWidth * 0.045) }}>
                    {runningCode}
                  </div>
                )}
              </div>
            )}
          </div>
        </div>
      </article>

      {active && (
        <>
          <textarea
            ref={keyboardInputRef}
            defaultValue=""
            aria-label={`Bàn phím điều khiển ${deviceName}`}
            className="pointer-events-none absolute h-px w-px opacity-0"
            onChange={(event) => handleKeyboardInput(event.target.value)}
            onKeyDown={handleHiddenKeyboardKeyDown}
          />
          <input
            ref={apkInputRef}
            type="file"
            accept=".apk,application/vnd.android.package-archive"
            className="hidden"
            onChange={(event) => void handleApkSelected(event)}
          />
          <DeviceActionPanel
            deviceName={deviceName}
            onClose={() => onActiveChange(serial, false)}
            onAction={handleAction}
            onNavigate={(keyCode) => void control({ action: 'key', keyCode })}
            disabledActions={[
              ...(isInstallingApk ? (['install'] as DeviceMirrorActionKey[]) : []),
              ...(mirrorEnabled ? (['delete'] as DeviceMirrorActionKey[]) : []),
            ]}
            screenPowerOff={screenPowerOff}
            placement={panelPlacement}
            leftOffset={isSideways ? Math.max(14, cardWidth - 204) : undefined}
          />
        </>
      )}
    </div>
  )
}

export default memo(DeviceMirrorCard)
