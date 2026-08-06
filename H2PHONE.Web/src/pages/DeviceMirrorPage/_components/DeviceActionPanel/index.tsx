import {
  CloseOutlined,
  CodeOutlined,
  DownloadOutlined,
  DeleteOutlined,
  EditOutlined,
  MobileOutlined,
  PoweroffOutlined,
  ReloadOutlined,
  RotateRightOutlined,
  SearchOutlined,
  SettingOutlined,
  ThunderboltOutlined,
  UploadOutlined,
} from '@ant-design/icons'
import { useLayoutEffect, useMemo, useRef, useState } from 'react'
import type { DeviceMirrorActionKey, DeviceMirrorNavigationKey } from '@/types/deviceMirror.types'

type Props = {
  deviceName: string
  onClose: () => void
  onAction: (key: DeviceMirrorActionKey) => void
  onNavigate: (keyCode: DeviceMirrorNavigationKey) => void
  disabledActions?: DeviceMirrorActionKey[]
  screenPowerOff?: boolean
  leftOffset?: number
}

const PANEL_GAP = 14
const VIEWPORT_GAP = 8

const actions: Array<{ key: DeviceMirrorActionKey; icon: React.ReactNode; label: string; danger?: boolean }> = [
  { key: 'refresh', icon: <ReloadOutlined />, label: 'Kết nối lại màn hình' },
  { key: 'settings', icon: <SettingOutlined />, label: 'Mở cài đặt Android' },
  { key: 'rename', icon: <EditOutlined />, label: 'Đổi tên' },
  { key: 'reboot', icon: <ReloadOutlined />, label: 'Khởi động lại', danger: true },
  { key: 'install', icon: <MobileOutlined />, label: 'Cài đặt APK' },
  { key: 'import', icon: <DownloadOutlined />, label: 'Nhập tệp' },
  { key: 'export', icon: <UploadOutlined />, label: 'Xuất tệp' },
  { key: 'adb', icon: <CodeOutlined />, label: 'Lệnh ADB' },
  { key: 'workflow', icon: <ThunderboltOutlined />, label: 'Chạy nhiệm vụ' },
  { key: 'power', icon: <PoweroffOutlined />, label: 'Tắt màn hình' },
  { key: 'rotate', icon: <RotateRightOutlined />, label: 'Xoay phải' },
  { key: 'delete', icon: <DeleteOutlined />, label: 'Xoá thiết bị', danger: true },
]

export default function DeviceActionPanel({
  deviceName,
  onClose,
  onAction,
  onNavigate,
  disabledActions = [],
  screenPowerOff = false,
  leftOffset,
}: Props) {
  const [search, setSearch] = useState('')
  const panelRef = useRef<HTMLElement | null>(null)
  const [panelLeft, setPanelLeft] = useState<number | undefined>(leftOffset)
  const visibleActions = useMemo(() => {
    const keyword = search.trim().toLocaleLowerCase('vi')
    return actions.filter((item) => item.label.toLocaleLowerCase('vi').includes(keyword))
  }, [search])

  useLayoutEffect(() => {
    const panel = panelRef.current
    const anchor = panel?.parentElement
    if (!panel || !anchor) return

    const updatePosition = () => {
      const anchorRect = anchor.getBoundingClientRect()
      const panelWidth = panel.getBoundingClientRect().width
      const preferredLeft = leftOffset ?? anchorRect.width + PANEL_GAP
      const preferredRight = anchorRect.left + preferredLeft + panelWidth

      // Keep the usual placement on the right, but flip the panel to the left
      // of the device when the right edge would be outside the viewport.
      setPanelLeft(preferredRight > window.innerWidth - VIEWPORT_GAP ? -panelWidth - PANEL_GAP : preferredLeft)
    }

    updatePosition()
    window.addEventListener('resize', updatePosition)
    window.addEventListener('scroll', updatePosition, true)
    const resizeObserver = new ResizeObserver(updatePosition)
    let observedElement: HTMLElement | null = anchor
    while (observedElement) {
      resizeObserver.observe(observedElement)
      observedElement = observedElement.parentElement
    }

    return () => {
      window.removeEventListener('resize', updatePosition)
      window.removeEventListener('scroll', updatePosition, true)
      resizeObserver.disconnect()
    }
  }, [leftOffset])

  return (
    <aside
      ref={panelRef}
      className="absolute left-[calc(100%+14px)] top-1/2 z-50 flex max-h-[min(640px,80vh)] w-[190px] -translate-y-1/2 flex-col overflow-hidden rounded-xl border border-[#AAD6FF] bg-white shadow-[0_12px_30px_rgba(37,99,235,0.24)]"
      style={panelLeft === undefined ? undefined : { left: panelLeft }}
    >
      <div className="flex items-center justify-between gap-2 border-b border-[#AAD6FF] bg-blue-50 px-3 py-2 text-[var(--theme-primary)]">
        <strong className="min-w-0 truncate text-sm">{deviceName}</strong>
        <button
          type="button"
          aria-label="Đóng chức năng"
          className="flex h-6 w-6 shrink-0 items-center justify-center rounded-md hover:bg-blue-100"
          onClick={onClose}
        >
          <CloseOutlined />
        </button>
      </div>

      <div className="border-b border-slate-100 p-2">
        <div className="flex items-center gap-2 rounded-lg bg-slate-100 px-2 py-1.5 text-slate-400">
          <SearchOutlined />
          <input
            className="min-w-0 flex-1 bg-transparent text-xs text-slate-700 outline-none"
            placeholder="Tìm chức năng"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </div>
      </div>

      <div className="min-h-0 flex-1 overflow-y-auto p-1.5">
        {visibleActions.map((item) => (
          <button
            key={item.key}
            type="button"
            disabled={disabledActions.includes(item.key)}
            className={`flex w-full items-center gap-2 rounded-lg px-2.5 py-2 text-left text-sm transition disabled:cursor-not-allowed disabled:opacity-50 ${disabledActions.includes(item.key) ? '' : 'hover:bg-blue-50'} ${item.danger ? 'text-red-500' : 'text-slate-600'}`}
            onClick={() => onAction(item.key)}
          >
            <span className="flex w-5 shrink-0 justify-center text-base text-slate-400">{item.icon}</span>
            <span className="truncate">{item.key === 'power' && screenPowerOff ? 'Bật màn hình' : item.label}</span>
          </button>
        ))}
      </div>

      <div className="grid h-10 shrink-0 grid-cols-3 border-t border-[#AAD6FF] bg-white">
        <button
          type="button"
          aria-label="Ứng dụng gần đây"
          className="flex items-center justify-center text-slate-700 transition hover:bg-blue-50"
          onClick={() => onNavigate('KEYCODE_APP_SWITCH')}
        >
          <span className="h-4 w-4 rounded-[2px] border-2 border-current" />
        </button>
        <button
          type="button"
          aria-label="Màn hình chính"
          className="flex items-center justify-center text-slate-700 transition hover:bg-blue-50"
          onClick={() => onNavigate('KEYCODE_HOME')}
        >
          <span className="h-[18px] w-[18px] rounded-full border-2 border-current" />
        </button>
        <button
          type="button"
          aria-label="Quay lại"
          className="flex items-center justify-center text-slate-700 transition hover:bg-blue-50"
          onClick={() => onNavigate('KEYCODE_BACK')}
        >
          <span className="h-0 w-0 border-b-[9px] border-r-[15px] border-t-[9px] border-b-transparent border-r-current border-t-transparent" />
        </button>
      </div>
    </aside>
  )
}
