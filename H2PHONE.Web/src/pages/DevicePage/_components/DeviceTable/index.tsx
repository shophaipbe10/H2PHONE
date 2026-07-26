import { ExperimentOutlined, FileSearchOutlined, StopOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { Button, Empty, Table, Tooltip } from 'antd'
import Badge from '@/components/Badge'
import type { ColumnsType } from 'antd/es/table'
import { getActionStatusColor, getActionStatusText, getDeviceKey, getPhoneStatusColor, getPhoneStatusText } from '../../helper'
import { type DeviceModelWithRealtime } from '@/types/devices.types'
import { formatDate } from '@/utils/formatDate'

type DeviceTableProps = {
  devices: DeviceModelWithRealtime[]
  loading: boolean
  randomLoading: boolean
  workflowLoading?: boolean
  workflowStopping?: boolean
  runningWorkflowDeviceIds?: string[]
  selectedDevice: DeviceModelWithRealtime | null
  onOpenRandom: (device: DeviceModelWithRealtime) => void
  onOpenWorkflow: (device: DeviceModelWithRealtime) => void
  onOpenLogs: (device: DeviceModelWithRealtime) => void
  onStopWorkflow: (device: DeviceModelWithRealtime) => void
}

export default function DeviceTable({
  devices,
  loading,
  randomLoading,
  workflowLoading = false,
  workflowStopping = false,
  runningWorkflowDeviceIds = [],
  selectedDevice,
  onOpenRandom,
  onOpenWorkflow,
  onOpenLogs,
  onStopWorkflow,
}: DeviceTableProps) {
  const columns: ColumnsType<DeviceModelWithRealtime> = [
    {
      title: 'Device ID',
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
      title: 'Device Name',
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
      width: 210,
      align: 'center',
      render: (_: unknown, record) => {
        const currentDeviceId = getDeviceKey(record)
        const selectedDeviceId = getDeviceKey(selectedDevice)

        const isRandomLoading = randomLoading && selectedDeviceId === currentDeviceId
        const isWorkflowLoading = runningWorkflowDeviceIds.includes(currentDeviceId)

        return (
          <div className="flex items-center justify-center gap-2">
            <Tooltip title="Random / Change device">
              <Button
                type="primary"
                shape="circle"
                icon={<ExperimentOutlined />}
                loading={isRandomLoading}
                disabled={workflowLoading}
                onClick={() => onOpenRandom(record)}
                className="!border-0 !shadow-[0_4px_12px_rgba(var(--theme-primary-rgb),0.28)]"
                style={{
                  background: 'linear-gradient(135deg, var(--theme-primary) 0%, var(--theme-accent) 100%)',
                  color: 'var(--text-on-primary)',
                }}
              />
            </Tooltip>

            <Tooltip title="Chạy workflow">
              <Button
                shape="circle"
                icon={<ThunderboltOutlined />}
                loading={isWorkflowLoading}
                disabled={workflowLoading && !isWorkflowLoading}
                onClick={() => onOpenWorkflow(record)}
                className="!border-amber-300 !bg-amber-50 !text-amber-700 hover:!border-amber-400 hover:!bg-amber-100"
              />
            </Tooltip>

            <Tooltip title="Xem workflow logs">
              <Button
                shape="circle"
                icon={<FileSearchOutlined />}
                onClick={() => onOpenLogs(record)}
                className="!border-blue-300 !bg-blue-50 !text-blue-700 hover:!border-blue-500 hover:!bg-blue-100"
              />
            </Tooltip>

            {isWorkflowLoading && (
              <Tooltip title="Dừng workflow">
                <Button
                  danger
                  shape="circle"
                  icon={<StopOutlined />}
                  loading={workflowStopping}
                  onClick={() => onStopWorkflow(record)}
                  aria-label="Dừng workflow"
                />
              </Tooltip>
            )}
          </div>
        )
      },
    },
  ]

  return (
    <div className="overflow-hidden rounded-3xl border border-[#AAD6FF] bg-[var(--bg-card)] shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <Table
        className="devices-table"
        rowKey={(record) => getDeviceKey(record)}
        loading={loading}
        columns={columns}
        dataSource={devices}
        pagination={false}
        locale={{
          emptyText: <Empty description="Chưa có thiết bị" />,
        }}
      />
    </div>
  )
}
