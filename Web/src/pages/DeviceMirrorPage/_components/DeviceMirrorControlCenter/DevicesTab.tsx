import {
  CodeOutlined,
  DownOutlined,
  FileSearchOutlined,
  PauseCircleOutlined,
  PlayCircleOutlined,
  StopOutlined,
  UpOutlined,
} from '@ant-design/icons'
import { Checkbox, Tooltip } from 'antd'
import { useMemo } from 'react'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import type { DeviceActionLoading, DeviceModelWithRealtime } from '@/types/devices.types'
import { getDeviceKey } from '@/utils/device'
import { getPhoneStatusColor, getPhoneStatusText } from '@/pages/DevicePage/helper'

type Props = {
  devices: DeviceModelWithRealtime[]
  selectedDevices: string[]
  runningWorkflowDeviceIds: string[]
  runningWorkflowNames: Record<string, string>
  runningLoginDates: Record<string, string>
  namedCycleRuleDeviceIds: string[]
  pendingImmediateStopDeviceIds: string[]
  waitingWorkflowNames: Record<string, string>
  gracefulStopDeviceIds: string[]
  actionsOpen: boolean
  actionLoading: DeviceActionLoading
  onSelectedDevicesChange: (deviceIds: string[]) => void
  onActionsOpenChange: (open: boolean) => void
  onRunWorkflow: () => void
  onStopNow: () => void
  onStopAfterCycle: () => void
  onContinue: () => void
  onOpenAdb: () => void
  onOpenLogs: () => void
}

const WORKFLOW_NAME_COLORS = [
  'text-emerald-700',
  'text-violet-700',
  'text-rose-700',
  'text-amber-800',
  'text-fuchsia-700',
  'text-orange-800',
  'text-lime-800',
  'text-purple-700',
  'text-red-700',
  'text-green-800',
] as const

function getLoginDateColor(loginDate: string): string | undefined {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(loginDate)) return undefined
  const day = Date.parse(`${loginDate}T00:00:00Z`) / 86_400_000
  if (!Number.isFinite(day)) return undefined
  const colors = ['#047857', '#7c3aed', '#be123c', '#92400e', '#a21caf', '#c2410c', '#4d7c0f', '#6d28d9']
  return colors[((day % colors.length) + colors.length) % colors.length]
}

export default function DevicesTab({
  devices,
  selectedDevices,
  runningWorkflowDeviceIds,
  runningWorkflowNames,
  runningLoginDates,
  namedCycleRuleDeviceIds,
  pendingImmediateStopDeviceIds,
  waitingWorkflowNames,
  gracefulStopDeviceIds,
  actionsOpen,
  actionLoading,
  onSelectedDevicesChange,
  onActionsOpenChange,
  onRunWorkflow,
  onStopNow,
  onStopAfterCycle,
  onContinue,
  onOpenAdb,
  onOpenLogs,
}: Props) {
  const deviceIds = useMemo(() => devices.map(getDeviceKey), [devices])
  const selectedDeviceSet = useMemo(() => new Set(selectedDevices), [selectedDevices])
  const runningDeviceSet = useMemo(() => new Set(runningWorkflowDeviceIds), [runningWorkflowDeviceIds])
  const gracefulStopDeviceSet = useMemo(() => new Set(gracefulStopDeviceIds), [gracefulStopDeviceIds])
  const namedCycleRuleDeviceSet = useMemo(() => new Set(namedCycleRuleDeviceIds), [namedCycleRuleDeviceIds])
  const pendingImmediateStopDeviceSet = useMemo(() => new Set(pendingImmediateStopDeviceIds), [pendingImmediateStopDeviceIds])
  const workflowNameColors = useMemo(() => {
    const names = [...new Set(Object.values(runningWorkflowNames))].sort((first, second) => first.localeCompare(second, 'vi'))
    return new Map(names.map((name, index) => [name, WORKFLOW_NAME_COLORS[index % WORKFLOW_NAME_COLORS.length]]))
  }, [runningWorkflowNames])
  const allSelected = deviceIds.length > 0 && deviceIds.every((deviceId) => selectedDeviceSet.has(deviceId))

  return (
    <div className="py-4">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2 text-sm font-semibold text-[var(--text-secondary)]">
        <span>Thiết bị ({devices.length})</span>
        <div className="flex items-center gap-3">
          <button
            type="button"
            className="text-sm font-medium text-blue-600 hover:text-blue-700"
            onClick={() => onSelectedDevicesChange(allSelected ? [] : deviceIds)}
          >
            {allSelected ? 'Bỏ chọn' : 'Chọn tất cả'}
          </button>
        </div>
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
              <ActionButton
                size="sm"
                icon={<PlayCircleOutlined />}
                disabled={actionLoading !== null}
                loading={actionLoading === 'run'}
                onClick={onRunWorkflow}
                className="w-full"
              >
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
              <ActionButton size="sm" variant="secondary" icon={<FileSearchOutlined />} onClick={onOpenLogs} className="w-full">
                Xem logs
              </ActionButton>
              <ActionButton size="sm" variant="secondary" icon={<CodeOutlined />} onClick={onOpenAdb} className="w-full">
                Lệnh ADB
              </ActionButton>
            </div>
          )}
        </div>
      )}

      <div className="max-h-[min(430px,calc(100vh-280px))] space-y-1 overflow-y-auto pr-1">
        {devices.map((device, index) => {
          const serial = getDeviceKey(device)
          const phoneStatusColor = getPhoneStatusColor(device)
          const phoneStatusText = getPhoneStatusText(device)
          const selected = selectedDeviceSet.has(serial)
          const workflowHasStopped = device.descriptionStatus?.trim().startsWith('Đã dừng') === true
          const isRunning = runningDeviceSet.has(serial) && !workflowHasStopped
          const isGracefulStopRequested = gracefulStopDeviceSet.has(serial)
          const isImmediateStopRequested = pendingImmediateStopDeviceSet.has(serial)
          const isNamedCycleRuleActive = namedCycleRuleDeviceSet.has(serial)
          const waitingWorkflowName = waitingWorkflowNames[serial.toLocaleLowerCase()]
          const workflowName = runningWorkflowNames[serial.toLocaleLowerCase()]
          const loginDate = runningLoginDates[serial.toLowerCase()]
          const loginDateColor = isRunning && loginDate ? getLoginDateColor(loginDate) : undefined
          const workflowStatusText = isImmediateStopRequested || isGracefulStopRequested ? 'Chờ dừng' : 'Đang chạy'
          const workflowBadgeText = waitingWorkflowName
            ? `Đang chờ ngày mới - ${waitingWorkflowName}`
            : workflowName ? `${workflowStatusText} - ${workflowName}` : workflowStatusText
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
              <span className="w-6 text-sm font-semibold text-blue-700">{String(index + 1).padStart(2, '0')}</span>
              <span className="min-w-0 flex-1">
                <span className={`block truncate text-base font-semibold ${isRunning && workflowName && !loginDateColor ? workflowNameColors.get(workflowName) : 'text-[var(--text-primary)]'}`} style={loginDateColor ? { color: loginDateColor } : undefined} title={loginDate ? `Ngày Login: ${loginDate}` : undefined}>
                  {device.model || device.Model || serial}
                </span>
                {device.descriptionStatus && (
                  <span className="mt-0.5 block truncate text-xs font-medium text-blue-600" title={device.descriptionStatus}>
                    {device.descriptionStatus}
                  </span>
                )}
              </span>
              <div className="flex shrink-0 items-center gap-1">
                <Badge tone={phoneStatusColor} className="!px-2.5 !py-1.5 !text-xs !font-semibold">
                  {phoneStatusText}
                </Badge>
                {isRunning && (
                  <Tooltip title={workflowBadgeText} placement="top">
                    <span className="min-w-0">
                      <Badge
                        tone={isImmediateStopRequested ? 'error' : isGracefulStopRequested ? 'warning' : waitingWorkflowName ? 'cyan' : isNamedCycleRuleActive ? 'purple' : 'processing'}
                        className="max-w-44 !px-2.5 !py-1.5 !text-xs !font-semibold"
                      >
                        <span className="block truncate">
                          {workflowBadgeText}
                        </span>
                      </Badge>
                    </span>
                  </Tooltip>
                )}
              </div>
            </label>
          )
        })}
      </div>
    </div>
  )
}
