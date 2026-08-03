import { DeleteOutlined, ExperimentOutlined, FileSearchOutlined, PauseCircleOutlined, PlayCircleOutlined, StopOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { Button, Empty, Table, Tooltip } from 'antd'
import Badge from '@/components/Badge'
import ListCardTable, { type ListCardColumn } from '@/components/ListCardTable'
import TablePagination from '@/components/TablePagination'
import WrapTable from '@/components/WrapTable'
import { useClientPagination } from '@/hooks/useClientPagination'
import { useMediaQuery } from '@/hooks/useMediaQuery'
import { getActionStatusColor, getActionStatusText, getDeviceKey, getPhoneStatusColor, getPhoneStatusText } from '../../helper'
import type { DeviceActionLoading, DeviceModelWithRealtime } from '@/types/devices.types'
import { formatDate } from '@/utils/formatDate'
import { memo, useMemo } from 'react'

type DeviceTableProps = {
  devices: DeviceModelWithRealtime[]
  loading: boolean
  randomLoading: boolean
  actionLoading?: DeviceActionLoading
  gracefulStopDeviceIds?: string[]
  runningWorkflowDeviceIds?: string[]
  selectedDevice: DeviceModelWithRealtime | null
  selectedDeviceIds: string[]
  onSelectedDeviceIdsChange: (deviceIds: string[]) => void
  onOpenRandom: (device: DeviceModelWithRealtime) => void
  onOpenWorkflow: (device: DeviceModelWithRealtime) => void
  onOpenLogs: (device: DeviceModelWithRealtime) => void
  onStopWorkflow: (device: DeviceModelWithRealtime) => void
  onStopWorkflowAfterCycle: (device: DeviceModelWithRealtime) => void
  onContinueWorkflow: (device: DeviceModelWithRealtime) => void
  onDelete: (device: DeviceModelWithRealtime) => void
}

function DeviceTable({
  devices,
  loading,
  randomLoading,
  actionLoading = null,
  gracefulStopDeviceIds = [],
  runningWorkflowDeviceIds = [],
  selectedDevice,
  selectedDeviceIds,
  onSelectedDeviceIdsChange,
  onOpenRandom,
  onOpenWorkflow,
  onOpenLogs,
  onStopWorkflow,
  onStopWorkflowAfterCycle,
  onContinueWorkflow,
  onDelete,
}: DeviceTableProps) {
  const isDesktop = useMediaQuery('(min-width: 768px)')
  const { currentPage, pageSize, pageData, showPagination, handlePageChange } = useClientPagination(devices)
  const selectedDeviceId = getDeviceKey(selectedDevice)
  const runningWorkflowIdSet = useMemo(() => new Set(runningWorkflowDeviceIds), [runningWorkflowDeviceIds])
  const gracefulStopIdSet = useMemo(() => new Set(gracefulStopDeviceIds), [gracefulStopDeviceIds])
  const renderActions = (record: DeviceModelWithRealtime) => {
    const currentDeviceId = getDeviceKey(record)
    const isRandomLoading = randomLoading && selectedDeviceId === currentDeviceId
    const isWorkflowLoading = runningWorkflowIdSet.has(currentDeviceId)
    const isGracefulStopRequested = gracefulStopIdSet.has(currentDeviceId)
    const isOffline = getPhoneStatusColor(record) === 'error'

    return (
      <div className="device-action-buttons flex flex-nowrap items-center justify-end gap-2">
        <Tooltip title="Tạo / Thay đổi thông tin thiết bị">
          <Button
            type="primary"
            shape="circle"
            icon={<ExperimentOutlined />}
            loading={isRandomLoading}
            disabled={isWorkflowLoading}
            onClick={() => onOpenRandom(record)}
            className="!h-10 !w-10 !min-w-10 !border-0 !shadow-[0_4px_12px_rgba(var(--theme-primary-rgb),0.28)]"
            style={{
              background: 'linear-gradient(135deg, var(--theme-primary) 0%, var(--theme-accent) 100%)',
              color: 'var(--text-on-primary)',
            }}
          />
        </Tooltip>
        <Tooltip title="Chạy luồng">
          <Button
            shape="circle"
            icon={<ThunderboltOutlined />}
            loading={isWorkflowLoading}
            disabled={isWorkflowLoading}
            onClick={() => onOpenWorkflow(record)}
            className="!h-10 !w-10 !min-w-10 !border-amber-300 !bg-amber-50 !text-amber-700 hover:!border-amber-400 hover:!bg-amber-100"
          />
        </Tooltip>
        <Tooltip title="Xem nhật ký luồng chạy">
          <Button
            shape="circle"
            icon={<FileSearchOutlined />}
            onClick={() => onOpenLogs(record)}
            className="!h-10 !w-10 !min-w-10 !border-blue-300 !bg-blue-50 !text-blue-700 hover:!border-blue-500 hover:!bg-blue-100"
          />
        </Tooltip>
        {isWorkflowLoading && !isGracefulStopRequested && (
          <Tooltip title="Dừng sau khi chạy xong lượt hiện tại">
            <Button
              shape="circle"
              icon={<PauseCircleOutlined />}
              loading={actionLoading === 'stop-after'}
              disabled={actionLoading !== null && actionLoading !== 'stop-after'}
              onClick={() => onStopWorkflowAfterCycle(record)}
              aria-label="Dừng vòng lặp sau lượt hiện tại"
              className="!h-10 !w-10 !min-w-10 !border-amber-300 !bg-amber-50 !text-amber-700 hover:!border-amber-400 hover:!bg-amber-100"
            />
          </Tooltip>
        )}
        {isWorkflowLoading && isGracefulStopRequested && (
          <Tooltip title="Tiếp tục chạy">
            <Button
              shape="circle"
              icon={<PlayCircleOutlined />}
              loading={actionLoading === 'continue'}
              disabled={actionLoading !== null && actionLoading !== 'continue'}
              onClick={() => onContinueWorkflow(record)}
              aria-label="Hủy yêu cầu dừng và tiếp tục chạy"
              className="!h-10 !w-10 !min-w-10 !border-emerald-300 !bg-emerald-50 !text-emerald-700 hover:!border-emerald-400 hover:!bg-emerald-100"
            />
          </Tooltip>
        )}
        {isWorkflowLoading && (
          <Tooltip title="Dừng ngay">
            <Button
              danger
              shape="circle"
              icon={<StopOutlined />}
              loading={actionLoading === 'stop'}
              disabled={actionLoading !== null && actionLoading !== 'stop'}
              onClick={() => onStopWorkflow(record)}
              aria-label="Dừng ngay"
              className="!h-10 !w-10 !min-w-10"
            />
          </Tooltip>
        )}
        <Tooltip title={isOffline ? 'Xoá thiết bị offline' : 'Chỉ có thể xoá thiết bị offline'}>
          <Button
            danger
            shape="circle"
            icon={<DeleteOutlined />}
            disabled={!isOffline}
            onClick={() => onDelete(record)}
            aria-label={`Xoá thiết bị ${currentDeviceId}`}
            className="!h-10 !w-10 !min-w-10"
          />
        </Tooltip>
      </div>
    )
  }

  const columns: ListCardColumn<DeviceModelWithRealtime>[] = [
    {
      title: 'Mã thiết bị',
      dataIndex: 'deviceId',
      key: 'deviceId',
      width: 220,
      className: 'device-id-column',
      mobile: { visible: true, className: 'min-[420px]:col-span-2' },
      render: (_: unknown, record) => (
        <div>
          <div className="whitespace-nowrap font-semibold text-[var(--text-primary)]">{getDeviceKey(record) || 'Không rõ'}</div>
          <div className="whitespace-nowrap text-xs text-[var(--text-tertiary)]">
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
      mobile: { visible: true },
      render: (model?: string) => <span className="font-medium text-[var(--text-secondary)]">{model?.trim() || '--'}</span>,
    },
    {
      title: 'Trạng thái điện thoại',
      key: 'phoneStatus',
      align: 'center',
      width: 180,
      mobile: { visible: true },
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
      mobile: { visible: true },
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
      mobile: { visible: true, className: 'min-[420px]:col-span-2' },
      render: (_: unknown, record) => <div className="flex justify-center">{renderActions(record)}</div>,
    },
  ]

  const pagination = showPagination && (
    <TablePagination
      current={currentPage}
      pageSize={pageSize}
      total={devices.length}
      className={isDesktop ? '' : 'mt-3 rounded-2xl !border-t-0 !bg-white !px-4'}
      onChange={handlePageChange}
    />
  )

  if (!isDesktop) {
    return (
      <>
        <ListCardTable
          rowKey={(record) => getDeviceKey(record)}
          loading={loading}
          columns={columns}
          dataSource={pageData}
          emptyText="Chưa có thiết bị"
          selectedRowKeys={selectedDeviceIds}
          onSelectedRowKeysChange={(keys) => onSelectedDeviceIdsChange(keys.map(String))}
        />
        {pagination}
      </>
    )
  }

  return (
    <WrapTable>
      <Table<DeviceModelWithRealtime>
        className="app-table devices-table"
        rowKey={(record) => getDeviceKey(record)}
        loading={loading}
        columns={columns}
        dataSource={pageData}
        pagination={false}
        scroll={{ x: 1400 }}
        locale={{ emptyText: <Empty description="Chưa có thiết bị" /> }}
        rowSelection={{
          columnWidth: 52,
          selectedRowKeys: selectedDeviceIds,
          onChange: (keys) => onSelectedDeviceIdsChange(keys.map(String)),
        }}
      />
      {pagination}
    </WrapTable>
  )
}

export default memo(DeviceTable)
