import { ClearOutlined, CloseOutlined, HolderOutlined, MenuOutlined } from '@ant-design/icons'
import { Input, message, Modal } from 'antd'
import { useMemo, useRef, useState } from 'react'
import { useOpenDeviceWallpaperPickerMutation, useRunDeviceCommandMutation } from '@/services/devices.service'
import { getScreenPowerAction, getScreenPowerOffFromDumpsys, notifyDeviceScreenPowerChanged } from '@/utils/deviceScreenPowerEvent'

type CommandResult = { deviceId: string; success: boolean; output: string }
type CommandItem = { name: string; command: string; action?: 'wallpaper' }
type TabKey = 'popular' | 'history' | 'commands'

type Props = {
  open: boolean
  deviceIds: string[]
  onClose: () => void
}

const defaultCommands: CommandItem[] = [
  { name: 'Tắt máy', command: 'shell reboot -p' },
  { name: 'Bật/tắt màn hình', command: 'shell input keyevent KEYCODE_POWER' },
  { name: 'Đổi hình nền', command: 'push anhnen.jpg và mở trình đặt hình nền', action: 'wallpaper' },
  { name: 'Bật tọa độ X Y', command: 'shell settings put system pointer_location 1' },
  { name: 'Tắt tọa độ X Y', command: 'shell settings put system pointer_location 0' },
  { name: 'Tăng âm lượng', command: 'shell input keyevent KEYCODE_VOLUME_UP' },
  { name: 'Giảm âm lượng', command: 'shell input keyevent KEYCODE_VOLUME_DOWN' },
  { name: 'Bật WIFI', command: 'shell svc wifi enable' },
  { name: 'Tắt WIFI', command: 'shell svc wifi disable' },
  { name: 'Màn hình chính', command: 'shell input keyevent KEYCODE_HOME' },
  { name: 'Quay lại', command: 'shell input keyevent KEYCODE_BACK' },
  { name: 'Mở cài đặt', command: 'shell am start -a android.settings.SETTINGS' },
]

export default function DeviceCommandModal({ open, deviceIds, onClose }: Props) {
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [activeTab, setActiveTab] = useState<TabKey>('popular')
  const [command, setCommand] = useState('')
  const [commandName, setCommandName] = useState('')
  const [customCommands, setCustomCommands] = useState<CommandItem[]>([])
  const [history, setHistory] = useState<CommandItem[]>([])
  const [results, setResults] = useState<CommandResult[]>([])
  const [runCommand, { isLoading }] = useRunDeviceCommandMutation()
  const [openWallpaperPicker, { isLoading: isOpeningWallpaper }] = useOpenDeviceWallpaperPickerMutation()

  const visibleCommands = useMemo(() => {
    if (activeTab === 'history') return history
    if (activeTab === 'commands') return [...defaultCommands, ...customCommands]
    return defaultCommands.slice(0, 4)
  }, [activeTab, customCommands, history])

  const execute = async () => {
    if (!command.trim() || deviceIds.length === 0) {
      message.warning(deviceIds.length ? 'Vui lòng nhập lệnh ADB' : 'Chưa chọn thiết bị')
      return
    }

    const executedCommand = command.trim()
    const screenPowerAction = getScreenPowerAction(executedCommand)
    const nextResults = await Promise.all(
      deviceIds.map(async (deviceId): Promise<CommandResult> => {
        try {
          const response = await runCommand({ deviceId, command: executedCommand }).unwrap()
          if (screenPowerAction) {
            await new Promise((resolve) => setTimeout(resolve, 250))
            const powerState = await runCommand({ deviceId, command: 'shell dumpsys power' }).unwrap()
            const screenPowerOff = getScreenPowerOffFromDumpsys(powerState.output)
            notifyDeviceScreenPowerChanged(
              deviceId,
              screenPowerOff == null ? screenPowerAction : screenPowerOff ? 'off' : 'on',
            )
          }
          return { deviceId, success: true, output: response.output }
        } catch (error: any) {
          return { deviceId, success: false, output: error?.data?.message || error?.message || 'Không thể chạy lệnh' }
        }
      }),
    )

    setResults(nextResults)
    setHistory((current) => [{ name: commandName.trim() || command.trim(), command: command.trim() }, ...current].slice(0, 30))
    const successCount = nextResults.filter((result) => result.success).length
    if (successCount === nextResults.length) message.success(`Đã chạy trên ${successCount} thiết bị`)
    else message.warning(`Thành công ${successCount}/${nextResults.length} thiết bị`)
  }

  const changeWallpaper = async () => {
    if (deviceIds.length === 0) {
      message.warning('Chưa chọn thiết bị')
      return
    }

    const nextResults = await Promise.all(
      deviceIds.map(async (deviceId): Promise<CommandResult> => {
        try {
          const response = await openWallpaperPicker({ deviceId }).unwrap()
          return { deviceId, success: true, output: response.output }
        } catch (error: any) {
          return { deviceId, success: false, output: error?.data?.message || error?.message || 'Không thể đổi hình nền' }
        }
      }),
    )

    setResults(nextResults)
    setHistory((current) => [defaultCommands[2], ...current].slice(0, 30))
    const successCount = nextResults.filter((result) => result.success).length
    if (successCount === nextResults.length) message.success(`Đã mở đặt hình nền trên ${successCount} thiết bị`)
    else message.warning(`Đổi hình nền thành công ${successCount}/${nextResults.length} thiết bị`)
  }

  const addCommand = () => {
    if (!commandName.trim() || !command.trim()) {
      message.warning('Nhập tên và lệnh ADB trước khi thêm')
      return
    }
    setCustomCommands((current) => [...current, { name: commandName.trim(), command: command.trim() }])
    setCommandName('')
    message.success('Đã thêm vào danh sách ADB')
  }

  const importFile = async (file?: File) => {
    if (!file) return
    setCommand((await file.text()).trim())
  }

  const tabs: Array<{ key: TabKey; label: string }> = [
    { key: 'popular', label: 'Lệnh phổ biến' },
    { key: 'history', label: 'Lịch sử' },
    { key: 'commands', label: 'Danh sách ADB' },
  ]

  return (
    <Modal
      rootClassName="device-command-modal"
      open={open}
      onCancel={onClose}
      footer={null}
      closable={false}
      centered
      width="min(1000px, calc(100vw - 24px))"
      destroyOnHidden
      styles={{
        content: {
          padding: 0,
          overflow: 'hidden',
          borderRadius: 16,
          border: '1px solid #AAD6FF',
          boxShadow: '0 18px 50px rgba(37, 99, 235, 0.22)',
        },
        body: { padding: 0 },
      }}
    >
      <div
        className="flex min-h-[350px] flex-col bg-[#F8FBFF] text-slate-700"
        onKeyDown={(event) => {
          if (event.ctrlKey && event.key === 'Enter') void execute()
        }}
      >
        <header className="flex h-16 items-center justify-between border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5">
          <h2 className="m-0 flex min-w-0 items-center gap-2 truncate text-xl font-semibold text-slate-700">
            <MenuOutlined className="text-base text-blue-600" /> Bảng điều khiển lệnh ADB - Thiết bị đã chọn ({deviceIds.length})
          </h2>
          <button
            type="button"
            onClick={onClose}
            aria-label="Đóng"
            className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#FEE4E2] text-base text-[#D92D20] transition hover:bg-[#FECDCA]"
          >
            <CloseOutlined />
          </button>
        </header>

        <div className="grid grid-cols-[98px_minmax(0,1fr)_105px_158px_104px] gap-3 border-b border-[#AAD6FF] bg-white px-4 py-3">
          <button
            type="button"
            onClick={() => fileInputRef.current?.click()}
            className="rounded-lg border border-[#AAD6FF] bg-blue-50 px-3 py-2 text-sm font-medium text-blue-600 transition hover:border-blue-400 hover:bg-blue-100"
          >
            Chọn tệp
          </button>
          <input
            ref={fileInputRef}
            type="file"
            accept=".txt,.adb,.sh"
            className="hidden"
            onChange={(event) => void importFile(event.target.files?.[0])}
          />
          <Input value={command} onChange={(event) => setCommand(event.target.value)} placeholder="Lệnh ADB" />
          <button
            type="button"
            disabled={isLoading || isOpeningWallpaper}
            onClick={() => void execute()}
            className="rounded-lg bg-blue-600 px-3 py-2 text-sm font-semibold text-white shadow-sm transition hover:bg-blue-700 disabled:opacity-50"
          >
            {isLoading || isOpeningWallpaper ? 'Đang chạy...' : 'Thực hiện'}
          </button>
          <Input value={commandName} onChange={(event) => setCommandName(event.target.value)} placeholder="Tên" />
          <button
            type="button"
            onClick={addCommand}
            className="rounded-lg border border-[#AAD6FF] bg-blue-50 px-3 py-2 text-sm font-medium text-blue-600 transition hover:border-blue-400 hover:bg-blue-100"
          >
            Thêm vào
          </button>
        </div>

        <div className="grid grid-cols-[420px_minmax(0,1fr)] border-b border-[#AAD6FF] bg-white">
          <nav className="flex items-center gap-2 border-r border-[#AAD6FF] px-3 py-2.5">
            {tabs.map((tab) => (
              <button
                key={tab.key}
                type="button"
                onClick={() => setActiveTab(tab.key)}
                className={`shrink-0 whitespace-nowrap rounded-lg px-4 py-2 text-sm font-medium transition ${
                  activeTab === tab.key
                    ? 'bg-blue-600 text-white shadow-sm'
                    : 'border border-[#D8EBFF] bg-blue-50/60 text-slate-600 hover:border-blue-300 hover:text-blue-600'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </nav>
          <div className="flex items-center justify-between px-3 py-2.5">
            <div className="flex items-center gap-2 text-sm font-semibold text-slate-600">
              <MenuOutlined className="text-blue-600" /> Nhật ký thực hiện
            </div>
            <button
              type="button"
              title="Xóa nhật ký"
              onClick={() => setResults([])}
              className="flex h-9 w-9 items-center justify-center rounded-lg border border-[#D8EBFF] bg-blue-50 text-base text-blue-600 transition hover:border-red-200 hover:bg-red-50 hover:text-red-500"
            >
              <ClearOutlined />
            </button>
          </div>
        </div>

        <div className="grid min-h-0 flex-1 grid-cols-[420px_minmax(0,1fr)] bg-[#F8FBFF]">
          <div className="max-h-[230px] overflow-y-auto border-r border-[#AAD6FF] bg-white py-1">
            {visibleCommands.length ? (
              visibleCommands.map((item, index) => (
                <button
                  key={`${item.name}-${index}`}
                  type="button"
                  onClick={() => {
                    if (item.action === 'wallpaper') {
                      void changeWallpaper()
                      return
                    }
                    setCommand(item.command)
                    setCommandName(item.name)
                  }}
                  disabled={item.action === 'wallpaper' && isOpeningWallpaper}
                  className="grid w-full grid-cols-[22px_22px_110px_minmax(0,1fr)] items-center gap-1 border-b border-slate-50 px-4 py-2 text-left text-sm transition last:border-b-0 hover:bg-blue-50"
                >
                  <HolderOutlined className="text-slate-500" />
                  <span className="text-slate-500">{index + 1}</span>
                  <span className="truncate">{item.name}</span>
                  <span className="truncate text-slate-600">{item.action === 'wallpaper' ? item.command : `adb ${item.command}`}</span>
                </button>
              ))
            ) : (
              <div className="px-4 py-8 text-center text-sm text-slate-400">Chưa có dữ liệu</div>
            )}
          </div>

          <div className="max-h-[230px] overflow-auto bg-[#F8FBFF] p-3">
            {results.length > 0 ? (
              <div className="space-y-2">
                {results.map((result) => (
                  <div key={result.deviceId} className="rounded-lg border border-[#AAD6FF] bg-white p-3 text-xs shadow-sm">
                    <div className={`mb-1 font-semibold ${result.success ? 'text-green-600' : 'text-red-500'}`}>
                      {result.deviceId} · {result.success ? 'Thành công' : 'Thất bại'}
                    </div>
                    <pre className="m-0 whitespace-pre-wrap break-all text-slate-600">{result.output}</pre>
                  </div>
                ))}
              </div>
            ) : (
              <div className="flex h-full items-center justify-center text-sm text-slate-400">Chưa có nhật ký thực hiện</div>
            )}
          </div>
        </div>

        <footer className="border-t border-[#AAD6FF] bg-white px-4 py-2 text-xs text-slate-400">
          Phím tắt: Đóng: Esc, Thực hiện: Ctrl + Enter
        </footer>
      </div>
    </Modal>
  )
}
