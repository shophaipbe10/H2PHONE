import { CodeOutlined, DownOutlined, PauseCircleOutlined, PlayCircleOutlined, StopOutlined, UpOutlined } from '@ant-design/icons'
import { Checkbox } from 'antd'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import type { DeviceActionLoading, DeviceModelWithRealtime } from '@/types/devices.types'
import { getDeviceKey } from '@/utils/device'
import { getPhoneStatusColor } from '@/pages/DevicePage/helper'

type Props = {
  devices: DeviceModelWithRealtime[]
  selectedDevices: string[]
  actionsOpen: boolean
  actionLoading: DeviceActionLoading
  onSelectedDevicesChange: (deviceIds: string[]) => void
  onActionsOpenChange: (open: boolean) => void
  onRunWorkflow: () => void
  onStopNow: () => void
  onStopAfterCycle: () => void
  onContinue: () => void
  onOpenAdb: () => void
}

export default function DevicesTab({
  devices,
  selectedDevices,
  actionsOpen,
  actionLoading,
  onSelectedDevicesChange,
  onActionsOpenChange,
  onRunWorkflow,
  onStopNow,
  onStopAfterCycle,
  onContinue,
  onOpenAdb,
}: Props) {
  const allSelected = devices.length > 0 && selectedDevices.length === devices.length

  return (
    <div className="py-4">
      <div className="mb-3 flex items-center justify-between text-sm font-semibold text-[var(--text-secondary)]">
        <span>Thiết bị ({devices.length})</span>
        <button
          type="button"
          className="text-sm font-medium text-blue-600 hover:text-blue-700"
          onClick={() => onSelectedDevicesChange(allSelected ? [] : devices.map(getDeviceKey))}
        >
          {allSelected ? 'Bỏ chọn' : 'Chọn tất cả'}
        </button>
      </div>

      {selectedDevices.length > 0 && (
        <div className="mb-3 overflow-hidden rounded-xl border border-[#AAD6FF] bg-[#F8FBFF]">
          <button
            type="button"
            onClick={() => onActionsOpenChange(!actionsOpen)}
            className="flex w-full items-center justify-between px-3 py-2.5 text-xs font-semibold text-blue-600 transition hover:bg-blue-50"
          >
            <span>Mở thao tác · {selectedDevices.length} thiết bị</span>
            {actionsOpen ? <UpOutlined /> : <DownOutlined />}
          </button>
          {actionsOpen && (
            <div className="grid grid-cols-2 gap-2 border-t border-[#D8EBFF] bg-white p-2">
              <ActionButton size="sm" icon={<PlayCircleOutlined />} onClick={onRunWorkflow} className="w-full">
                Chạy luồng
              </ActionButton>
              <ActionButton
                size="sm"
                variant="danger"
                icon={<StopOutlined />}
                disabled={actionLoading !== null}
                loading={actionLoading === 'stop'}
                onClick={onStopNow}
                className="w-full"
              >
                Dừng ngay
              </ActionButton>
              <ActionButton
                size="sm"
                variant="warning"
                icon={<PauseCircleOutlined />}
                disabled={actionLoading !== null}
                loading={actionLoading === 'stop-after'}
                onClick={onStopAfterCycle}
                className="w-full"
              >
                Dừng sau lượt hiện tại
              </ActionButton>
              <ActionButton
                size="sm"
                variant="success"
                icon={<PlayCircleOutlined />}
                disabled={actionLoading !== null}
                loading={actionLoading === 'continue'}
                onClick={onContinue}
                className="w-full"
              >
                Tiếp tục
              </ActionButton>
              <ActionButton size="sm" variant="secondary" icon={<CodeOutlined />} onClick={onOpenAdb} className="col-span-2 w-full">
                Lệnh ADB
              </ActionButton>
            </div>
          )}
        </div>
      )}

      <div className="max-h-[360px] space-y-1 overflow-y-auto pr-1">
        {devices.map((device, index) => {
          const serial = getDeviceKey(device)
          const isOnline = getPhoneStatusColor(device) === 'success'
          const selected = selectedDevices.includes(serial)
          return (
            <label
              key={serial}
              className={`flex cursor-pointer items-center gap-2 rounded-xl px-3 py-2.5 transition ${selected ? 'bg-blue-50' : 'hover:bg-slate-50'}`}
            >
              <Checkbox
                checked={selected}
                onChange={(event) =>
                  onSelectedDevicesChange(
                    event.target.checked ? [...selectedDevices, serial] : selectedDevices.filter((item) => item !== serial),
                  )
                }
              />
              <span className="w-6 text-xs text-slate-400">{String(index + 1).padStart(2, '0')}</span>
              <span className="min-w-0 flex-1 truncate text-sm text-[var(--text-secondary)]">{device.model || device.Model || serial}</span>
              <Badge tone={isOnline ? 'success' : 'error'}>{isOnline ? 'Online' : 'Offline'}</Badge>
            </label>
          )
        })}
      </div>
    </div>
  )
}
