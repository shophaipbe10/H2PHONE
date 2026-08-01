import { useDeferredValue, useEffect, useMemo, useRef, useState } from 'react'
import { Drawer, Empty } from 'antd'
import { CloseOutlined, ReloadOutlined } from '@ant-design/icons'
import Badge from '@/components/Badge'
import ActionButton from '@/components/ActionButton'
import { useGetWorkflowLogsQuery } from '@/services/workFlow.service'
import type { WorkflowLogItem, WorkflowLogStatus } from '@/types/workFlow.type'
import { formatDate } from '@/utils/formatDate'
import './index.css'

type Props = {
  open: boolean
  deviceId: string
  onClose: () => void
}

const LOG_RENDER_STEP = 200

const consoleStatus: Record<WorkflowLogStatus, { label: string; className: string }> = {
  running: { label: 'RUN ', className: 'text-blue-700' },
  success: { label: ' OK ', className: 'text-emerald-700' },
  failed: { label: 'ERR ', className: 'text-red-700' },
  stopped: { label: 'STOP', className: 'text-amber-700' },
}

const splitWorkflowLogMessage = (message: string) => {
  const contextMarker = '\n└─ Code:'
  const contextIndex = message.indexOf(contextMarker)

  if (contextIndex < 0) {
    return { message, context: null }
  }

  return {
    message: message.slice(0, contextIndex),
    context: message.slice(contextIndex + 2),
  }
}

export default function DeviceWorkflowLogDrawer({ open, deviceId, onClose }: Props) {
  const consoleRef = useRef<HTMLDivElement | null>(null)
  const [visibleLogCount, setVisibleLogCount] = useState(LOG_RENDER_STEP)
  const { data: logs = [], isLoading, isFetching, refetch } = useGetWorkflowLogsQuery(undefined, { skip: !open })
  const deferredLogs = useDeferredValue(logs)

  const deviceLogs = useMemo(() => {
    return deferredLogs.filter((item) => item.deviceId === deviceId).reverse()
  }, [deferredLogs, deviceId])

  const failedCount = useMemo(() => deviceLogs.filter((item) => item.status === 'failed').length, [deviceLogs])
  const visibleLogs = useMemo(() => deviceLogs.slice(-visibleLogCount), [deviceLogs, visibleLogCount])

  useEffect(() => {
    const consoleElement = consoleRef.current
    if (!consoleElement) return

    consoleElement.scrollTop = consoleElement.scrollHeight
  }, [visibleLogs])

  return (
    <Drawer
      rootClassName="device-workflow-log-drawer"
      open={open}
      onClose={onClose}
      width="min(920px, 92vw)"
      destroyOnHidden
      closable={false}
      title={
        <div>
          <div className="font-bold text-[var(--text-primary)]">Thông tin luồng làm việc</div>
          <div className="mt-1 font-mono text-xs font-normal text-[var(--text-tertiary)]">{deviceId || '--'}</div>
        </div>
      }
      extra={
        <div className="flex items-center gap-2">
          <Badge tone="blue">Thời gian thực</Badge>
          <Badge tone={failedCount > 0 ? 'error' : 'default'}>Lỗi: {failedCount}</Badge>
          <ActionButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()} className="h-8">
            Làm mới
          </ActionButton>
          <button
            type="button"
            onClick={onClose}
            aria-label="Đóng"
            className="flex h-8 w-8 items-center justify-center rounded-lg border border-red-200 bg-red-50 text-red-600 hover:border-red-400 hover:bg-red-100"
          >
            <CloseOutlined />
          </button>
        </div>
      }
      footer={null}
    >
      <section className="overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <div className="flex items-center justify-between border-b border-[#AAD6FF] bg-blue-50 px-4 py-3 font-mono text-xs text-[var(--text-secondary)]">
          <div className="flex items-center gap-2">
            <span className="h-2.5 w-2.5 rounded-full bg-red-400" />
            <span className="h-2.5 w-2.5 rounded-full bg-amber-400" />
            <span className="h-2.5 w-2.5 rounded-full bg-emerald-400" />
            <span className="ml-2 font-semibold">Nhật ký</span>
          </div>
          <span>{deviceLogs.length} dòng</span>
        </div>

        <div
          ref={consoleRef}
          className="workflow-log-console h-[calc(100vh-190px)] min-h-[420px] overflow-auto bg-slate-50 p-4 font-mono text-[13px] leading-6"
        >
          {isLoading ? (
            <div className="text-blue-700">$ đang tải nhật ký luồng...</div>
          ) : deviceLogs.length === 0 ? (
            <div className="flex h-full items-center justify-center">
              <Empty description="Chưa có nhật ký luồng của thiết bị này" />
            </div>
          ) : (
            <>
              {visibleLogCount < deviceLogs.length && (
                <div className="mb-3 flex justify-center">
                  <ActionButton variant="neutral" size="sm" onClick={() => setVisibleLogCount((count) => count + LOG_RENDER_STEP)}>
                    Xem thêm nhật ký cũ ({deviceLogs.length - visibleLogCount})
                  </ActionButton>
                </div>
              )}
              {visibleLogs.map((item: WorkflowLogItem) => {
                const status = consoleStatus[item.status] || consoleStatus.running
                const isWorkflowEnded = (item.nodeType === 'end' && item.status === 'success') || item.status === 'stopped'
                const logContent = splitWorkflowLogMessage(item.message)

                return (
                  <div key={item.id}>
                    <div className={`console-line console-line-${item.status} border-l-2 py-1 pl-3`}>
                      <div className={`flex min-w-max items-start gap-2 whitespace-pre-wrap ${status.className}`}>
                        <span className="opacity-70">[{formatDate(item.createdAt, 'date-time')}]</span>
                        <span className="font-bold">[{status.label}]</span>
                        <span>[{item.workflowName || 'chưa lưu'}]</span>
                        <span className="font-semibold">[{item.actionText || item.nodeId || 'node'}]</span>
                        <span>{logContent.message}</span>
                      </div>
                      {logContent.context && (
                        <div className="whitespace-pre-wrap pl-1 font-semibold text-slate-600">{logContent.context}</div>
                      )}
                      {item.errorMessage && (
                        <div className="whitespace-pre-wrap pl-1 font-semibold text-red-700">└─ {item.errorMessage}</div>
                      )}
                    </div>
                    {isWorkflowEnded && (
                      <div className="my-3 flex items-center gap-3 text-[10px] font-bold uppercase tracking-[0.18em] text-blue-500">
                        <span className="h-px flex-1 bg-blue-300" />
                        <span>Kết thúc luồng</span>
                        <span className="h-px flex-1 bg-blue-300" />
                      </div>
                    )}
                  </div>
                )
              })}
            </>
          )}
        </div>
      </section>
    </Drawer>
  )
}
