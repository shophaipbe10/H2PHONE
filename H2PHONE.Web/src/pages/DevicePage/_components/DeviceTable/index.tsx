import { ExperimentOutlined, FileSearchOutlined, PauseCircleOutlined, StopOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { Button, Empty, Spin, Table, Tooltip } from 'antd'
import Badge from '@/components/Badge'
import type { ColumnsType } from 'antd/es/table'
import { getActionStatusColor, getActionStatusText, getDeviceKey, getPhoneStatusColor, getPhoneStatusText } from '../../helper'
import { type DeviceModelWithRealtime } from '@/types/devices.types'
import { formatDate } from '@/utils/formatDate'

type DeviceTableProps = {
  devices: DeviceModelWithRealtime[]
  loading: boolean
  randomLoading: boolean
  workflowStopping?: boolean
  workflowGracefulStopping?: boolean
  runningWorkflowDeviceIds?: string[]
  selectedDevice: DeviceModelWithRealtime | null
  onOpenRandom: (device: DeviceModelWithRealtime) => void
  onOpenWorkflow: (device: DeviceModelWithRealtime) => void
  onOpenLogs: (device: DeviceModelWithRealtime) => void
  onStopWorkflow: (device: DeviceModelWithRealtime) => void
  onStopWorkflowAfterCycle: (device: DeviceModelWithRealtime) => void
}

export default function DeviceTable({
  devices,
  loading,
  randomLoading,
  workflowStopping = false,
  workflowGracefulStopping = false,
  runningWorkflowDeviceIds = [],
  selectedDevice,
  onOpenRandom,
  onOpenWorkflow,
  onOpenLogs,
  onStopWorkflow,
  onStopWorkflowAfterCycle,
}: DeviceTableProps) {
  const renderActions = (record: DeviceModelWithRealtime) => {
    const currentDeviceId = getDeviceKey(record)
    const selectedDeviceId = getDeviceKey(selectedDevice)
    const isRandomLoading = randomLoading && selectedDeviceId === currentDeviceId
    const isWorkflowLoading = runningWorkflowDeviceIds.includes(currentDeviceId)

    return (
      <div className="flex flex-nowrap items-center justify-end gap-2">
        <Tooltip title="Tạo / Thay đổi thông tin thiết bị"><Button type="primary" shape="circle" icon={<ExperimentOutlined />} loading={isRandomLoading} disabled={isWorkflowLoading} onClick={() => onOpenRandom(record)} className="!h-10 !w-10 !min-w-10 !border-0 !shadow-[0_4px_12px_rgba(var(--theme-primary-rgb),0.28)]" style={{ background: 'linear-gradient(135deg, var(--theme-primary) 0%, var(--theme-accent) 100%)', color: 'var(--text-on-primary)' }} /></Tooltip>
        <Tooltip title="Chạy luồng"><Button shape="circle" icon={<ThunderboltOutlined />} loading={isWorkflowLoading} disabled={isWorkflowLoading} onClick={() => onOpenWorkflow(record)} className="!h-10 !w-10 !min-w-10 !border-amber-300 !bg-amber-50 !text-amber-700 hover:!border-amber-400 hover:!bg-amber-100" /></Tooltip>
        <Tooltip title="Xem nhật ký luồng chạy"><Button shape="circle" icon={<FileSearchOutlined />} onClick={() => onOpenLogs(record)} className="!h-10 !w-10 !min-w-10 !border-blue-300 !bg-blue-50 !text-blue-700 hover:!border-blue-500 hover:!bg-blue-100" /></Tooltip>
        {isWorkflowLoading && <Tooltip title="Dừng sau khi chạy xong lượt hiện tại"><Button shape="circle" icon={<PauseCircleOutlined />} loading={workflowGracefulStopping} disabled={workflowStopping} onClick={() => onStopWorkflowAfterCycle(record)} aria-label="Dừng vòng lặp sau lượt hiện tại" className="!h-10 !w-10 !min-w-10 !border-amber-300 !bg-amber-50 !text-amber-700 hover:!border-amber-400 hover:!bg-amber-100" /></Tooltip>}
        {isWorkflowLoading && <Tooltip title="Dừng ngay"><Button danger shape="circle" icon={<StopOutlined />} loading={workflowStopping} disabled={workflowGracefulStopping} onClick={() => onStopWorkflow(record)} aria-label="Dừng ngay" className="!h-10 !w-10 !min-w-10" /></Tooltip>}
      </div>
    )
  }

  const columns: ColumnsType<DeviceModelWithRealtime> = [
    {
      title: 'Mã thiết bị',
      dataIndex: 'deviceId',
      key: 'deviceId',
      render: (_: unknown, record) => (
        <div>
          <div className="font-semibold text-[var(--text-primary)]">{getDeviceKey(record) || 'Không rõ'}</div>
          <div className="text-xs text-[var(--text-tertiary)]">
            PhoneType: {record.phoneType ?? '-'} | OS: {record.originOS ?? '-'}
          </div>
        </div>
      ),
    },
    {
      title: 'Tên thiết bị',
      dataIndex: 'model',
      key: 'model',
      width: 180,
      render: (model?: string) => (
        <span className="font-medium text-[var(--text-secondary)]">{model?.trim() || '--'}</span>
      ),
    },
    {
      title: 'Trạng thái điện thoại',
      key: 'phoneStatus',
      align: 'center',
      width: 180,
      render: (_: unknown, record) => <Badge tone={getPhoneStatusColor(record)}>{getPhoneStatusText(record)}</Badge>,
    },
    {
      title: 'Thời gian cập nhật',
      dataIndex: 'updatedAt',
      key: 'updatedAt',
      align: 'center',
      width: 250,
      render: (updatedAt?: string) => (
        <span className="text-sm text-[var(--text-secondary)]">{formatDate(updatedAt, 'date-time') || '--'}</span>
      ),
    },
    {
      title: 'Trạng thái xử lý',
      key: 'actionStatus',
      width: 350,
      align: 'center',
      render: (_: unknown, record) => (
        <div className="space-y-1">
          <Badge tone={getActionStatusColor(record)}>{getActionStatusText(record)}</Badge>

          {record.errorMessage && <div className="line-clamp-2 text-xs text-red-500">{record.errorMessage}</div>}
        </div>
      ),
    },
    {
      title: 'Thao tác',
      key: 'actions',
      width: 310,
      align: 'center',
      fixed: 'right',
      render: (_: unknown, record) => <div className="flex justify-center">{renderActions(record)}</div>,
    },
  ]

  return (
    <>
      <div className="hidden overflow-hidden rounded-3xl border border-[#AAD6FF] bg-[var(--bg-card)] shadow-[0px_4px_4px_0px_#ACC9FF99] md:block">
        <Table
        className="devices-table"
        rowKey={(record) => getDeviceKey(record)}
        loading={loading}
        columns={columns}
        dataSource={devices}
        pagination={false}
        scroll={{ x: 1400 }}
        locale={{
          emptyText: <Empty description="Chưa có thiết bị" />,
        }}
        />
      </div>

      <div className="flex flex-col gap-3 md:hidden">
        {loading ? (
          <div className="flex min-h-40 items-center justify-center rounded-2xl border border-[#AAD6FF] bg-white"><Spin /></div>
        ) : devices.length === 0 ? (
          <div className="rounded-2xl border border-[#AAD6FF] bg-white p-8"><Empty description="Chưa có thiết bị" /></div>
        ) : devices.map((record) => (
          <article key={getDeviceKey(record)} className="rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0">
                <div className="break-all font-semibold text-[var(--text-primary)]">{getDeviceKey(record) || 'Không rõ'}</div>
                <div className="mt-1 text-xs text-[var(--text-tertiary)]">PhoneType: {record.phoneType ?? '-'} · OS: {record.originOS ?? '-'}</div>
              </div>
              <Badge tone={getPhoneStatusColor(record)}>{getPhoneStatusText(record)}</Badge>
            </div>
            <div className="my-3 grid grid-cols-2 gap-3 border-y border-blue-100 py-3 text-sm">
          <div><div className="text-xs text-[var(--text-tertiary)]">Tên thiết bị</div><div className="mt-1 font-medium text-[var(--text-secondary)]">{record.model?.trim() || '--'}</div></div>
              <div><div className="text-xs text-[var(--text-tertiary)]">Cập nhật</div><div className="mt-1 text-xs text-[var(--text-secondary)]">{formatDate(record.updatedAt, 'date-time') || '--'}</div></div>
              <div className="col-span-2"><div className="text-xs text-[var(--text-tertiary)]">Trạng thái xử lý</div><div className="mt-1"><Badge tone={getActionStatusColor(record)}>{getActionStatusText(record)}</Badge></div>{record.errorMessage && <div className="mt-1 text-xs text-red-500">{record.errorMessage}</div>}</div>
            </div>
            {renderActions(record)}
          </article>
        ))}
      </div>
    </>
  )
}
