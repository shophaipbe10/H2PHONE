import GradientButton from '@/components/GradientButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ChoiceButton from '@/components/ChoiceButton'
import NavigationTabs from '@/components/NavigationTabs'
import { useRunDeviceCommandMutation } from '@/services/devices.service'
import { CloseOutlined, CodeOutlined, CopyOutlined, DesktopOutlined, PlayCircleOutlined } from '@ant-design/icons'
import { Drawer, Form, message } from 'antd'
import { useMemo, useState } from 'react'

type Tool = 'adb' | 'scrcpy'
type CommandResult = { deviceId: string; success: boolean; output: string }

type Props = {
  open: boolean
  deviceIds: string[]
  onClose: () => void
}

const adbSamples = [
  { group: 'Điều hướng', name: 'Màn hình chính', command: 'shell input keyevent KEYCODE_HOME' },
  { group: 'Điều hướng', name: 'Quay lại', command: 'shell input keyevent KEYCODE_BACK' },
  { group: 'Điều hướng', name: 'Ứng dụng gần đây', command: 'shell input keyevent KEYCODE_APP_SWITCH' },
  { group: 'Điều hướng', name: 'Bật / tắt màn hình', command: 'shell input keyevent KEYCODE_POWER' },
  { group: 'Thiết bị', name: 'Thông tin thiết bị', command: 'shell getprop' },
  { group: 'Thiết bị', name: 'Kích thước màn hình', command: 'shell wm size' },
  { group: 'Thiết bị', name: 'Mật độ màn hình', command: 'shell wm density' },
  { group: 'Thiết bị', name: 'Pin', command: 'shell dumpsys battery' },
  { group: 'Thiết bị', name: 'Chụp ảnh màn hình', command: 'exec-out screencap -p' },
  { group: 'Thiết bị', name: 'Bật tọa độ X/Y', command: 'shell settings put system pointer_location 1' },
  { group: 'Thiết bị', name: 'Tắt tọa độ X/Y', command: 'shell settings put system pointer_location 0' },
  { group: 'Mạng', name: 'Bật Wi-Fi', command: 'shell svc wifi enable' },
  { group: 'Mạng', name: 'Tắt Wi-Fi', command: 'shell svc wifi disable' },
  { group: 'Mạng', name: 'Địa chỉ IP', command: 'shell ip addr show wlan0' },
  { group: 'Ứng dụng', name: 'Danh sách package', command: 'shell pm list packages' },
  { group: 'Ứng dụng', name: 'Mở cài đặt', command: 'shell am start -a android.settings.SETTINGS' },
  { group: 'Ứng dụng', name: 'Dừng ứng dụng (sửa package)', command: 'shell am force-stop com.example.app' },
  { group: 'Ứng dụng', name: 'Xóa dữ liệu (sửa package)', command: 'shell pm clear com.example.app' },
  { group: 'Nhập liệu', name: 'Chạm (sửa x y)', command: 'shell input tap 500 800' },
  { group: 'Nhập liệu', name: 'Vuốt lên', command: 'shell input swipe 500 1400 500 400 350' },
  { group: 'Nhập liệu', name: 'Nhập chữ (sửa nội dung)', command: 'shell input text xin%schao' },
  { group: 'Hệ thống', name: 'Khởi động lại', command: 'reboot' },
]

const scrcpySamples = [
  { group: 'Cửa sổ', name: 'Mở điều khiển', command: '' },
  { group: 'Cửa sổ', name: 'Luôn nổi trên cùng', command: '--always-on-top' },
  { group: 'Cửa sổ', name: 'Toàn màn hình', command: '--fullscreen' },
  { group: 'Cửa sổ', name: 'Tắt màn hình điện thoại', command: '--turn-screen-off' },
  { group: 'Hiệu năng', name: 'Giới hạn 720p', command: '--max-size=720' },
  { group: 'Hiệu năng', name: 'Giới hạn 30 FPS', command: '--max-fps=30' },
  { group: 'Hiệu năng', name: '720p / 30 FPS', command: '--max-size=720 --max-fps=30' },
  { group: 'Chế độ', name: 'Chỉ xem, không điều khiển', command: '--no-control' },
  { group: 'Chế độ', name: 'Không phát âm thanh', command: '--no-audio' },
  { group: 'Chế độ', name: 'Giữ máy luôn thức', command: '--stay-awake' },
]

export default function DeviceCommandDrawer({ open, deviceIds, onClose }: Props) {
  const [form] = Form.useForm()
  const [tool, setTool] = useState<Tool>('adb')
  const [command, setCommand] = useState('shell input keyevent KEYCODE_HOME')
  const [results, setResults] = useState<CommandResult[]>([])
  const [runCommand, { isLoading }] = useRunDeviceCommandMutation()
  const samples = tool === 'adb' ? adbSamples : scrcpySamples
  const groups = useMemo(() => [...new Set(samples.map((sample) => sample.group))], [samples])

  const changeTool = (value: string | number) => {
    const nextTool = String(value) as Tool
    setTool(nextTool)
    setCommand(nextTool === 'adb' ? adbSamples[0].command : scrcpySamples[0].command)
    setResults([])
  }

  const execute = async () => {
    if (!deviceIds.length) return
    if (tool === 'adb' && !command.trim()) {
      message.warning('Vui lòng chọn hoặc nhập lệnh ADB')
      return
    }

    const nextResults = await Promise.all(
      deviceIds.map(async (deviceId): Promise<CommandResult> => {
        try {
          const response = await runCommand({ deviceId, tool, command }).unwrap()
          return { deviceId, success: true, output: response.output }
        } catch (error: any) {
          const output = error?.data?.message || error?.message || 'Không thể chạy lệnh'
          return { deviceId, success: false, output }
        }
      }),
    )

    setResults(nextResults)
    const successCount = nextResults.filter((result) => result.success).length
    if (successCount === nextResults.length) message.success(`Đã chạy trên ${successCount} thiết bị`)
    else message.warning(`Thành công ${successCount}/${nextResults.length} thiết bị`)
  }

  return (
    <Drawer
      rootClassName="device-command-drawer"
      open={open}
      onClose={onClose}
      width="min(760px, 100vw)"
      closable={false}
      destroyOnClose
      styles={{
        header: { padding: 0, borderBottom: 'none' },
        body: { padding: 0, background: 'var(--bg-base)' },
        footer: { padding: 0, borderTop: 'none' },
      }}
      footer={
        <div className="flex flex-col-reverse gap-3 border-t border-[#AAD6FF] bg-white px-4 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF] sm:flex-row sm:items-center sm:justify-between sm:px-5">
          <div className="text-xs text-[var(--text-tertiary)]">Lệnh chạy trực tiếp trên thiết bị</div>
          <div className="flex flex-col-reverse gap-3 sm:flex-row">
            <GradientButton variant="neutral" onClick={onClose} className="w-full border border-[#AAD6FF] hover:border-[#2350DB] sm:w-auto">
              Đóng
            </GradientButton>
            <GradientButton
              className="w-full sm:w-auto"
              icon={<PlayCircleOutlined />}
              loading={isLoading}
              disabled={!deviceIds.length}
              onClick={execute}
            >
              {tool === 'adb' ? `Chạy trên ${deviceIds.length} thiết bị` : `Mở ${deviceIds.length} cửa sổ scrcpy`}
            </GradientButton>
          </div>
        </div>
      }
      title={
        <div className="flex items-center justify-between gap-3 border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-4 py-4 sm:px-5">
          <div className="flex min-w-0 items-center gap-3">
            <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-lg text-white shadow-lg shadow-blue-100">
              <CodeOutlined />
            </div>
            <div className="min-w-0">
              <div className="truncate font-bold text-[var(--text-primary)]">Công cụ điều khiển điện thoại</div>
              <div className="mt-1 text-xs font-normal text-[var(--text-tertiary)]">Chạy trực tiếp, không qua workflow</div>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Đóng bảng công cụ"
            className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#FEE4E2] text-[#D92D20] transition hover:bg-[#FECDCA]"
          >
            <CloseOutlined />
          </button>
        </div>
      }
    >
      <Form form={form} layout="vertical" className="flex flex-col gap-4 p-3 sm:p-5">
        <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <div className="flex flex-col gap-3 border-b border-slate-100 pb-3 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <div className="font-bold text-[var(--text-primary)]">Chọn công cụ</div>
              <div className="mt-1 text-xs text-[var(--text-tertiary)]">Lệnh được gửi tới từng thiết bị đang chọn.</div>
            </div>
            <Badge tone={deviceIds.length ? 'blue' : 'default'}>{deviceIds.length} thiết bị</Badge>
          </div>
          <NavigationTabs
            compact
            fullWidth
            activeKey={tool}
            onChange={changeTool}
            items={[
              { label: 'Lệnh ADB', key: 'adb', icon: <CodeOutlined /> },
              { label: 'Mở scrcpy', key: 'scrcpy', icon: <DesktopOutlined /> },
            ]}
          />
        </section>

        <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <div>
            <div className="font-bold text-[var(--text-primary)]">Lệnh mẫu</div>
            <div className="mt-1 text-xs text-[var(--text-tertiary)]">Chọn nhanh một thao tác, sau đó có thể sửa nội dung bên dưới.</div>
          </div>
          <div className="max-h-[300px] space-y-4 overflow-y-auto rounded-xl border border-[#AAD6FF] bg-blue-50/40 p-3">
            {groups.map((group) => (
              <div key={group}>
                <div className="mb-2 text-xs font-bold uppercase tracking-wide text-slate-500">{group}</div>
                <div className="flex flex-wrap gap-2">
                  {samples
                    .filter((sample) => sample.group === group)
                    .map((sample) => (
                      <ChoiceButton
                        key={`${group}-${sample.name}`}
                        onClick={() => setCommand(sample.command)}
                        active={command === sample.command}
                      >
                        {sample.name}
                      </ChoiceButton>
                    ))}
                </div>
              </div>
            ))}
          </div>
        </section>

        <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <div>
            <div className="font-bold text-[var(--text-primary)]">{tool === 'adb' ? 'Lệnh ADB' : 'Tùy chọn scrcpy'}</div>
            <div className="mt-1 text-xs text-[var(--text-tertiary)]">Có thể chỉnh sửa lệnh trước khi chạy.</div>
          </div>
          <FloatingField
            name="deviceCommand"
            label={tool === 'adb' ? 'Nhập lệnh ADB' : 'Nhập tùy chọn scrcpy'}
            type="textarea"
            value={command}
            onChange={(value) => setCommand(String(value ?? ''))}
            style={STYLES.DEFAULT}
          />
        </section>

        {results.length > 0 && (
          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="font-bold text-[var(--text-primary)]">Kết quả</div>
            <div className="space-y-3">
              {results.map((result) => (
                <div key={result.deviceId} className="min-w-0 overflow-hidden rounded-xl border border-[#AAD6FF] bg-white">
                  <div className="flex min-w-0 items-center justify-between gap-3 border-b border-[#AAD6FF] bg-blue-50/60 px-3 py-2">
                    <div className="flex min-w-0 flex-wrap items-center gap-2">
                      <span className="break-all text-xs font-bold text-[var(--text-primary)]">{result.deviceId}</span>
                      <Badge tone={result.success ? 'success' : 'error'} className="px-2 py-1">
                        {result.success ? 'Thành công' : 'Thất bại'}
                      </Badge>
                    </div>
                    <button type="button" title="Sao chép output" onClick={() => navigator.clipboard.writeText(result.output)}>
                      <CopyOutlined />
                    </button>
                  </div>
                  <pre className="m-0 max-h-56 overflow-auto whitespace-pre-wrap break-all bg-white p-3 text-xs text-[var(--text-secondary)]">
                    {result.output}
                  </pre>
                </div>
              ))}
            </div>
          </section>
        )}
      </Form>
    </Drawer>
  )
}
