import type { ReactNode } from 'react'
import {
  AimOutlined,
  AudioOutlined,
  ApiOutlined,
  AppstoreAddOutlined,
  BorderOutlined,
  CodeOutlined,
  DownloadOutlined,
  EditOutlined,
  GlobalOutlined,
  KeyOutlined,
  MobileOutlined,
  PlayCircleOutlined,
  PoweroffOutlined,
  SearchOutlined,
  FileSearchOutlined,
  SwapOutlined,
  TagsOutlined,
  WifiOutlined,
} from '@ant-design/icons'
import { Handle, Position, type Node, type NodeProps } from '@xyflow/react'
import type { AdbFlowNodeData, AdbNodeType } from '../../../../types/workFlow.type'

type AdbFlowNodeType = Node<AdbFlowNodeData, 'adbNode'>

const iconMap: Record<AdbNodeType, ReactNode> = {
  start: <PlayCircleOutlined />,
  end: <PoweroffOutlined />,
  start_app: <PlayCircleOutlined />,
  open_web: <GlobalOutlined />,
  save_data: <TagsOutlined />,
  workflow_cycle: <SwapOutlined />,
  join_flow: <SwapOutlined />,
  repeat_recaptcha: <SwapOutlined />,
  install_app: <AppstoreAddOutlined />,
  check_apk_download: <DownloadOutlined />,
  touch: <AimOutlined />,
  click_element: <SearchOutlined />,
  extract_element: <FileSearchOutlined />,
  check_invite_code: <SearchOutlined />,
  type_text: <EditOutlined />,
  swipe: <SwapOutlined />,
  press_key: <BorderOutlined />,
  shell: <CodeOutlined />,
  change_phone: <MobileOutlined />,
  get_variable: <DownloadOutlined />,
  set_proxy: <WifiOutlined />,
  connect_wifi: <WifiOutlined />,
  api_request: <ApiOutlined />,
  set_variable: <TagsOutlined />,
  random_text: <KeyOutlined />,
  captcha: <AudioOutlined />,
}

const subTextMap: Record<AdbNodeType, string> = {
  save_data: 'Ghi dữ liệu và tăng bộ đếm',
  workflow_cycle: 'Tự chọn mã và luồng theo lượt',
  join_flow: 'Chạy các flow đã chọn theo thứ tự',
  repeat_recaptcha: 'Lặp reCAPTCHA đến khi đạt điều kiện',
  start: 'Bắt đầu',
  end: 'Kết thúc',
  start_app: 'Mở app',
  open_web: 'Mở đường dẫn',
  install_app: 'Cài file APK',
  check_apk_download: 'Kiểm tra thông báo tải APK',
  touch: 'Chạm màn hình',
  click_element: 'Tìm và click',
  extract_element: 'Đọc dữ liệu và lưu vào biến',
  check_invite_code: 'So sánh mã mời trên app với code đang chạy',
  type_text: 'Nhập text',
  swipe: 'Thao tác vuốt',
  press_key: 'Sự kiện phím',
  shell: 'ADB shell',
  change_phone: 'Thông tin máy',
  get_variable: 'Lấy proxy / phone / OTP',
  set_proxy: 'Gắn proxy cho máy',
  connect_wifi: 'Kết nối và kiểm tra Internet Wi-Fi',
  api_request: 'HTTP request custom',
  set_variable: 'Lưu giá trị thủ công',
  random_text: 'Tạo mật khẩu ngẫu nhiên',
  captcha: 'Ghi âm CAPTCHA và lưu text vào biến',
}

export default function AdbFlowNode({ data, selected }: NodeProps<AdbFlowNodeType>) {
  const nodeType = data.type
  const isCircle = nodeType === 'start' || nodeType === 'end'
  const actionText = data.actionText?.trim() || subTextMap[nodeType]

  return (
    <div
      className={[
        'relative flex items-center justify-center overflow-visible border bg-white text-[var(--text-primary)] transition-all duration-200',
        selected
          ? 'border-[var(--theme-primary)] shadow-[0_0_0_4px_rgba(37,99,235,0.15),0_12px_30px_rgba(15,23,42,0.12)]'
          : 'border-[var(--border-default)] shadow-[0_10px_24px_rgba(15,23,42,0.08)]',
        isCircle ? 'h-[74px] w-[74px] rounded-full' : 'min-h-[64px] w-[190px] rounded-xl px-4 py-3',
        nodeType === 'start' ? 'border-green-300 bg-green-50' : nodeType === 'end' ? 'border-red-300 bg-red-50' : '',
      ].join(' ')}
    >
      {nodeType !== 'start' && (
        <Handle
          type="target"
          position={Position.Left}
          className="!left-[-7px] !h-3.5 !w-3.5 !border-2 !border-white !bg-[#2563EB] !shadow-[0_0_10px_rgba(37,99,235,0.45)]"
        />
      )}

      {isCircle ? (
        <div className="flex flex-col items-center justify-center text-center">
          <span className="text-base">{iconMap[nodeType]}</span>
          <span className="mt-1 text-xs font-bold">{data.label}</span>
        </div>
      ) : (
        <div className="flex w-full min-w-0 items-center justify-start gap-3">
          <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-base text-blue-600">
            {iconMap[nodeType]}
          </div>

          <div className="min-w-0 flex-1 overflow-hidden">
            <div className="truncate text-sm font-bold leading-5 text-[var(--text-primary)]">{data.label}</div>

            <div className="block max-w-full truncate text-[11px] font-medium leading-4 text-[var(--text-tertiary)]" title={actionText}>
              {actionText}
            </div>
          </div>
        </div>
      )}

      {nodeType !== 'end' && (
        <Handle
          type="source"
          position={Position.Right}
          className="!right-[-7px] !h-3.5 !w-3.5 !border-2 !border-white !bg-[#2563EB] !shadow-[0_0_10px_rgba(37,99,235,0.45)]"
        />
      )}
    </div>
  )
}
