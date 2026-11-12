import { Empty, Form, message } from 'antd'
import { useCallback, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { useLocation } from 'react-router-dom'
import PageSkeleton from '@/components/PageSkeleton'
import { ROUTES } from '@/constants/routes'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { useDeleteOfflineDeviceMutation, useGetDevicesQuery } from '@/services/devices.service'
import { useGetRunningWorkflowDetailsQuery, useGetWorkflowFoldersQuery, useGetWorkflowsQuery, useRunWorkflowMutation } from '@/services/workFlow.service'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import { notiError } from '@/utils/notiError'
import { getGroupedWorkflowOptions } from '@/utils/workflowOptions'
import { getLoginRunOptions, isAutoLoginWorkflow as checkAutoLoginWorkflow } from '@/utils/workflowLogin'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'
import type { DeviceModelWithRealtime } from '@/types/devices.types'
import { getDeviceKey } from '@/utils/device'
import DeviceCommandModal from '../DevicePage/_components/DeviceCommandModal'
import DeviceWorkflowLogDrawer from '../DevicePage/_components/DeviceWorkflowLogDrawer'
import WorkflowRunModal from '../DevicePage/_components/WorkflowRunModal'
import DeviceMirrorControlCenter from './_components/DeviceMirrorControlCenter'
import DeviceMirrorCard from './_components/DeviceMirrorCard'

const defaultDisplaySettings: DeviceMirrorDisplaySettings = {
  activeWidth: 360,
  inactiveWidth: 240,
  inactiveQuality: 1080,
  inactiveFps: 30,
  deviceLabelOpacity: 1,
  deviceLabelColor: '#38BDF8',
  deviceCodeVisible: true,
  deviceIdVisible: true,
  runningCodeVisible: true,
  groupByWorkflow: false,
  screenGap: 16,
  smallScreenLayout: 'auto',
  fixedColumns: 4,
}

export default function DeviceMirrorPage() {
  const [workflowForm] = Form.useForm()
  const workflowRunBodyRef = useRef<HTMLDivElement | null>(null)
  const location = useLocation()
  const { data: devices = [], isLoading } = useGetDevicesQuery()
  const { data: runningWorkflows = [] } = useGetRunningWorkflowDetailsQuery(undefined, { pollingInterval: 2000, skipPollingIfUnfocused: true })
  const runningCodes = useMemo(
    () => Object.fromEntries(runningWorkflows.map((item) => [item.deviceId.toLowerCase(), item.currentCode?.trim() || ''])),
    [runningWorkflows],
  )
  const workflowGroups = useMemo(() => {
    const runningByDevice = new Map(runningWorkflows.map((item) => [item.deviceId.toLowerCase(), item]))
    const groups = new Map<string, { name: string; entries: Array<{ device: DeviceModelWithRealtime; index: number }> }>()
    devices.forEach((device, index) => {
      const running = runningByDevice.get(getDeviceKey(device).toLowerCase())
      const key = running ? running.workflowId || `name:${running.workflowName || 'unsaved'}` : 'idle'
      const name = running ? running.workflowName?.trim() || 'Luồng chưa lưu' : 'Chưa chạy luồng'
      if (!groups.has(key)) groups.set(key, { name, entries: [] })
      groups.get(key)!.entries.push({ device, index })
    })
    return [...groups.entries()]
      .sort(([first], [second]) => first === 'idle' ? 1 : second === 'idle' ? -1 : 0)
      .map(([key, group]) => ({ key, ...group }))
  }, [devices, runningWorkflows])
  const [deleteOfflineDevice] = useDeleteOfflineDeviceMutation()
  const { confirmDelete } = useDeleteConfirmAction()
  const [activeDevice, setActiveDevice] = useState<string | null>(null)
  const [selectedDevices, setSelectedDevices] = useState<string[]>([])
  const mirrorSectionRef = useRef<HTMLElement | null>(null)
  const deviceGridRef = useRef<HTMLDivElement | null>(null)
  const [deviceGridWidth, setDeviceGridWidth] = useState(0)
  const selectionStartRef = useRef<{ x: number; y: number } | null>(null)
  const [selectionRect, setSelectionRect] = useState<{ left: number; top: number; width: number; height: number } | null>(null)
  const [commandDevices, setCommandDevices] = useState<string[]>([])
  const [logDevices, setLogDevices] = useState<string[]>([])
  const [workflowDeviceIds, setWorkflowDeviceIds] = useState<string[]>([])
  const [runningWorkflowDeviceIds, setRunningWorkflowDeviceIds] = useState<string[]>([])
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()
  const [displaySettings, setDisplaySettings] = useState(defaultDisplaySettings)
  const columnWidth = displaySettings.inactiveWidth + 6
  const gridColumnCount = Math.max(
    1,
    Math.floor((deviceGridWidth + displaySettings.screenGap) / (columnWidth + displaySettings.screenGap)),
  )
  const activeRequiredWidth = displaySettings.activeWidth + 6 + 14 + 190
  const isDeviceMirrorRoute = location.pathname === ROUTES.DEVICE_MIRROR
  const requestedStreamOptions = useMemo(
    () => ({ maxSize: displaySettings.inactiveQuality, maxFps: displaySettings.inactiveFps }),
    [displaySettings.inactiveFps, displaySettings.inactiveQuality],
  )
  const streamOptions = useDebouncedValue(requestedStreamOptions, 300)
  const workflowModalOpen = workflowDeviceIds.length > 0
  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery(undefined, { skip: !workflowModalOpen })
  const { data: folders = [], isLoading: isLoadingFolders } = useGetWorkflowFoldersQuery(undefined, { skip: !workflowModalOpen })
  const [runWorkflow] = useRunWorkflowMutation()
  const isRunningSelectedWorkflow = workflowDeviceIds.some((deviceId) => runningWorkflowDeviceIds.includes(deviceId))
  const workflowOptions = useMemo(
    () => getGroupedWorkflowOptions(workflows, folders),
    [workflows, folders],
  )
  const isAutoLoginWorkflow = checkAutoLoginWorkflow(selectedWorkflowId, workflows, folders)
  const handleActiveChange = useCallback((serial: string, active: boolean) => {
    setActiveDevice(active ? serial : null)
  }, [])

  useLayoutEffect(() => {
    const grid = deviceGridRef.current
    if (!grid) return

    const updateWidth = () => setDeviceGridWidth(grid.getBoundingClientRect().width)
    updateWidth()
    const resizeObserver = new ResizeObserver(updateWidth)
    resizeObserver.observe(grid)
    return () => resizeObserver.disconnect()
  }, [devices.length])
  const handleOpenAdb = useCallback((deviceId: string) => setCommandDevices([deviceId]), [])
  const handleOpenWorkflow = useCallback((deviceId: string) => {
    setWorkflowDeviceIds([deviceId])
    setSelectedWorkflowId(undefined)
    workflowForm.resetFields()
  }, [workflowForm])
  const handleCloseWorkflow = useCallback(() => {
    setWorkflowDeviceIds([])
    setSelectedWorkflowId(undefined)
    workflowForm.resetFields()
  }, [workflowForm])
  const handleRunWorkflow = useCallback(async () => {
    if (!selectedWorkflowId || workflowDeviceIds.length === 0) return

    try {
      const values = await workflowForm.validateFields()
      const loginOptions = getLoginRunOptions(values, isAutoLoginWorkflow)
      const workflowId = selectedWorkflowId
      const deviceIds = [...workflowDeviceIds]
      setRunningWorkflowDeviceIds((current) => [...new Set([...current, ...deviceIds])])
      handleCloseWorkflow()
      try {
        await runWorkflow({
          deviceIds,
          workflowId,
          runMode: isAutoLoginWorkflow ? 'parallel' : 'sequential',
          ...loginOptions,
        }).unwrap()
      } finally {
        setRunningWorkflowDeviceIds((current) => current.filter((deviceId) => !deviceIds.includes(deviceId)))
      }
      message.success('Đã bắt đầu chạy nhiệm vụ')
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form: workflowForm, scrollBody: workflowRunBodyRef.current })
        return
      }
      notiError(error, 'Chạy nhiệm vụ thất bại')
    }
  }, [handleCloseWorkflow, runWorkflow, selectedWorkflowId, workflowDeviceIds, workflowForm, isAutoLoginWorkflow])
  const updateMarqueeSelection = useCallback((clientX: number, clientY: number) => {
    const section = mirrorSectionRef.current
    const start = selectionStartRef.current
    if (!section || !start) return

    const sectionBounds = section.getBoundingClientRect()
    const current = { x: clientX - sectionBounds.left, y: clientY - sectionBounds.top }
    const nextRect = {
      left: Math.min(start.x, current.x),
      top: Math.min(start.y, current.y),
      width: Math.abs(current.x - start.x),
      height: Math.abs(current.y - start.y),
    }
    setSelectionRect(nextRect)

    const selectionBounds = {
      left: sectionBounds.left + nextRect.left,
      right: sectionBounds.left + nextRect.left + nextRect.width,
      top: sectionBounds.top + nextRect.top,
      bottom: sectionBounds.top + nextRect.top + nextRect.height,
    }
    const selected = Array.from(section.querySelectorAll<HTMLElement>('[data-device-mirror-card]'))
      .filter((card) => {
        const bounds = card.getBoundingClientRect()
        return bounds.left < selectionBounds.right && bounds.right > selectionBounds.left && bounds.top < selectionBounds.bottom && bounds.bottom > selectionBounds.top
      })
      .map((card) => card.dataset.deviceMirrorCard as string)
    setSelectedDevices(selected)
  }, [])
  const handleDeleteOfflineDevice = useCallback((deviceId: string, deviceName: string) => {
    confirmDelete({
      title: 'Xoá thiết bị offline?',
      description: `Thiết bị ${deviceName} sẽ bị xoá khỏi danh sách. Nếu kết nối lại, thiết bị sẽ tự động được thêm lại.`,
      confirmText: 'Xoá thiết bị',
      onConfirm: async () => {
        try {
          await deleteOfflineDevice(deviceId).unwrap()
          message.success('Đã xoá thiết bị offline')
        } catch (error) {
          notiError(error, 'Không thể xoá thiết bị')
          return false
        }
      },
    })
  }, [confirmDelete, deleteOfflineDevice])

  const renderDeviceCard = (device: DeviceModelWithRealtime, index: number, position: number, grouped: boolean) => {
    const serial = getDeviceKey(device)
    const deviceName = device.model || device.Model || serial
    const naturalColumn = position % gridColumnCount
    const availableWidthOnRight = deviceGridWidth - naturalColumn * (columnWidth + displaySettings.screenGap)
    const moveActiveToNextRow = !grouped && activeDevice === serial && availableWidthOnRight < activeRequiredWidth
    return (
      <div
        key={serial}
        data-device-mirror-card={serial}
        className={grouped ? 'shrink-0' : undefined}
        style={grouped
          ? { width: activeDevice === serial ? displaySettings.activeWidth + 6 : columnWidth }
          : moveActiveToNextRow ? { gridColumnStart: 1 } : undefined}
      >
        <DeviceMirrorCard
          serial={serial}
          deviceName={deviceName}
          deviceStatus={device.deviceStatus}
          deviceStatusCode={device.status}
          order={index + 1}
          screenWidth={activeDevice === serial ? displaySettings.activeWidth : displaySettings.inactiveWidth}
          labelOpacity={displaySettings.deviceLabelOpacity}
          labelColor={displaySettings.deviceLabelColor}
          deviceCodeVisible={displaySettings.deviceCodeVisible}
          deviceIdVisible={displaySettings.deviceIdVisible}
          runningCodeVisible={displaySettings.runningCodeVisible}
          runningCode={runningCodes[serial.toLowerCase()]}
          streamOptions={streamOptions}
          active={activeDevice === serial}
          selected={selectedDevices.includes(serial)}
          onActiveChange={handleActiveChange}
          onOpenAdb={handleOpenAdb}
          onOpenWorkflow={handleOpenWorkflow}
          onDelete={() => handleDeleteOfflineDevice(serial, deviceName)}
        />
      </div>
    )
  }

  return (
    <div>
      {isLoading ? (
        <PageSkeleton />
      ) : (
        <section ref={mirrorSectionRef} className="relative h-[calc(100dvh-104px)] min-h-[680px] overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
          {isDeviceMirrorRoute && (
            <div className="absolute right-4 top-4 z-[60]">
              <DeviceMirrorControlCenter
                devices={devices}
                selectedDevices={selectedDevices}
                value={displaySettings}
                onChange={setDisplaySettings}
                onSelectedDevicesChange={setSelectedDevices}
                onOpenAdb={setCommandDevices}
                onOpenLogs={setLogDevices}
              />
            </div>
          )}
          <div
            className="h-full overflow-auto px-5 pb-5 pt-7 sm:px-7 sm:pb-7 sm:pt-8"
            onPointerDown={(event) => {
              if (event.button !== 0 || (event.target as HTMLElement).closest('[data-device-mirror-card]')) return
              const sectionBounds = mirrorSectionRef.current?.getBoundingClientRect()
              if (!sectionBounds) return
              event.currentTarget.setPointerCapture(event.pointerId)
              selectionStartRef.current = { x: event.clientX - sectionBounds.left, y: event.clientY - sectionBounds.top }
              setSelectedDevices([])
              updateMarqueeSelection(event.clientX, event.clientY)
            }}
            onPointerMove={(event) => {
              if (selectionStartRef.current) updateMarqueeSelection(event.clientX, event.clientY)
            }}
            onPointerUp={(event) => {
              if (!selectionStartRef.current) return
              selectionStartRef.current = null
              setSelectionRect(null)
              if (event.currentTarget.hasPointerCapture(event.pointerId)) event.currentTarget.releasePointerCapture(event.pointerId)
            }}
            onPointerCancel={() => {
              selectionStartRef.current = null
              setSelectionRect(null)
            }}
          >
            {devices.length === 0 ? (
              <div className="flex h-full min-h-96 items-center justify-center">
                <Empty description="Chưa có thiết bị kết nối" />
              </div>
            ) : (
              <div
                ref={deviceGridRef}
                className={displaySettings.groupByWorkflow
                  ? 'flex w-full flex-col'
                  : 'grid content-start justify-start transition-[gap] duration-200'}
                style={displaySettings.groupByWorkflow
                  ? { gap: Math.max(24, displaySettings.screenGap) }
                  : { gap: displaySettings.screenGap, gridTemplateColumns: `repeat(auto-fill, ${columnWidth}px)` }}
              >
                {displaySettings.groupByWorkflow
                  ? workflowGroups.map((group) => (
                      <section key={group.key} className="flex flex-col gap-3">
                        <div className="flex items-center gap-2 border-b border-[#93C5FD] pb-2 text-sm font-semibold text-[var(--text-secondary)]">
                          <span className="break-all">{group.name}</span>
                          <span className="rounded-full border border-[#AAD6FF] bg-blue-50 px-2 py-0.5 text-xs text-blue-700">
                            {group.entries.length} thiết bị
                          </span>
                        </div>
                        <div className="flex flex-wrap items-start" style={{ gap: displaySettings.screenGap }}>
                          {group.entries.map(({ device, index }, position) => renderDeviceCard(device, index, position, true))}
                        </div>
                      </section>
                    ))
                  : devices.map((device, index) => renderDeviceCard(device, index, index, false))}
              </div>
            )}
          </div>
          {selectionRect && (
            <div
              className="pointer-events-none absolute z-50 border-2 border-blue-500 bg-blue-400/20"
              style={selectionRect}
            />
          )}
        </section>
      )}

      {isDeviceMirrorRoute && (
        <>
          <DeviceCommandModal open={commandDevices.length > 0} deviceIds={commandDevices} onClose={() => setCommandDevices([])} />
          <DeviceWorkflowLogDrawer open={logDevices.length > 0} deviceIds={logDevices} onClose={() => setLogDevices([])} />
          <WorkflowRunModal
            open={workflowModalOpen}
            form={workflowForm}
            deviceIds={workflowDeviceIds}
            workflowId={selectedWorkflowId}
            workflowOptions={workflowOptions}
            isAutoLoginWorkflow={isAutoLoginWorkflow}
            scrollBodyRef={workflowRunBodyRef}
            loading={isLoadingWorkflows || isLoadingFolders}
            running={isRunningSelectedWorkflow}
            onWorkflowChange={setSelectedWorkflowId}
            onRun={() => void handleRunWorkflow()}
            onClose={handleCloseWorkflow}
          />
        </>
      )}
    </div>
  )
}
