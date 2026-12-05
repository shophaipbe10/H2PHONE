import { CrownOutlined, PushpinOutlined, SettingOutlined } from '@ant-design/icons'
import { Form, message, Popover, Tooltip } from 'antd'
import { useMemo, useRef, useState } from 'react'
import { MdOutlinePhoneIphone } from 'react-icons/md'
import { IMAGES } from '@/constants/IMAGES'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'
import type { DeviceActionLoading, DeviceModelWithRealtime } from '@/types/devices.types'
import {
  useContinueWorkflowAfterCycleMutation,
  useGetRunningWorkflowDetailsQuery,
  useGetPendingStopAfterCycleWorkflowsQuery,
  useGetWorkflowsQuery,
  useGetWorkflowFoldersQuery,
  useRunWorkflowMutation,
  useStopWorkflowAfterCycleMutation,
  useStopWorkflowMutation,
} from '@/services/workFlow.service'
import { notiError } from '@/utils/notiError'
import { getGroupedWorkflowOptions } from '@/utils/workflowOptions'
import { getLoginRunOptions, isAutoLoginWorkflow as checkAutoLoginWorkflow } from '@/utils/workflowLogin'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { useRegisterRegPhoneRunNowDevicesMutation } from '@/services/options.service'
import { useLocalStorageState } from '@/hooks/useLocalStorageState'
import { beginBulkWorkflowAction, endBulkWorkflowAction, showBulkWorkflowActionResult } from '@/utils/bulkWorkflowAction'
import WorkflowRunModal from '@/pages/DevicePage/_components/WorkflowRunModal'
import DevicesTab from './DevicesTab'
import SettingsTab from './SettingsTab'
import VersionTab from './VersionTab'

type Props = {
  devices: DeviceModelWithRealtime[]
  selectedDevices: string[]
  value: DeviceMirrorDisplaySettings
  onChange: (value: DeviceMirrorDisplaySettings) => void
  onSelectedDevicesChange: (deviceIds: string[]) => void
  onOpenAdb: (deviceIds: string[]) => void
  onOpenLogs: (deviceIds: string[]) => void
}

type CenterTab = 'devices' | 'settings' | 'version'

const CONTROL_CENTER_PINNED_KEY = 'deviceMirrorControlCenterPinned'

export default function DeviceMirrorControlCenter({
  devices,
  selectedDevices,
  value,
  onChange,
  onSelectedDevicesChange,
  onOpenAdb,
  onOpenLogs,
}: Props) {
  const [workflowForm] = Form.useForm()
  const workflowRunBodyRef = useRef<HTMLDivElement | null>(null)
  const [pinned, setPinned] = useLocalStorageState(CONTROL_CENTER_PINNED_KEY, false)
  const [popoverOpen, setPopoverOpen] = useState(pinned)
  const [centerTab, setCenterTab] = useState<CenterTab>('devices')
  const [actionsOpen, setActionsOpen] = useState(false)
  const [workflowOpen, setWorkflowOpen] = useState(false)
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string>()
  const [startingWorkflowDeviceIds, setStartingWorkflowDeviceIds] = useState<string[]>([])
  const [startingWorkflowNames, setStartingWorkflowNames] = useState<Record<string, string>>({})
  const [actionLoading, setActionLoading] = useState<DeviceActionLoading>(null)

  const { data: workflows = [], isLoading: workflowsLoading } = useGetWorkflowsQuery(undefined, { skip: !workflowOpen })
  const { data: folders = [], isLoading: foldersLoading } = useGetWorkflowFoldersQuery(undefined, { skip: !workflowOpen })
  const { data: runningWorkflowDetails = [] } = useGetRunningWorkflowDetailsQuery(undefined, {
    pollingInterval: 2000,
    skipPollingIfUnfocused: true,
  })
  const { data: gracefulStopDeviceIds = [] } = useGetPendingStopAfterCycleWorkflowsQuery(undefined, {
    pollingInterval: 2000,
    skipPollingIfUnfocused: true,
  })
  const [runWorkflow] = useRunWorkflowMutation()
  const [registerRegPhoneRunNowDevices] = useRegisterRegPhoneRunNowDevicesMutation()
  const [stopWorkflow] = useStopWorkflowMutation()
  const [stopWorkflowAfterCycle] = useStopWorkflowAfterCycleMutation()
  const [continueWorkflowAfterCycle] = useContinueWorkflowAfterCycleMutation()
  const runningWorkflowDeviceIds = useMemo(
    () => [...new Set([...runningWorkflowDetails.map((item) => item.deviceId), ...startingWorkflowDeviceIds])],
    [runningWorkflowDetails, startingWorkflowDeviceIds],
  )
  const runningWorkflowNames = useMemo(
    () => ({
      ...startingWorkflowNames,
      ...Object.fromEntries(
        runningWorkflowDetails.map((item) => [item.deviceId.toLocaleLowerCase(), item.workflowName?.trim() || 'Luồng chưa lưu']),
      ),
    }),
    [runningWorkflowDetails, startingWorkflowNames],
  )
  const runningLoginDates = useMemo(
    () => Object.fromEntries(
      runningWorkflowDetails
        .filter((item) => item.loginDate)
        .map((item) => [item.deviceId.toLowerCase(), item.loginDate!]),
    ),
    [runningWorkflowDetails],
  )
  const namedCycleRuleDeviceIds = useMemo(
    () => runningWorkflowDetails.filter((item) => item.isNamedCycleRuleActive).map((item) => item.deviceId),
    [runningWorkflowDetails],
  )
  const pendingImmediateStopDeviceIds = useMemo(
    () => runningWorkflowDetails.filter((item) => item.isStopRequested).map((item) => item.deviceId),
    [runningWorkflowDetails],
  )
  const waitingWorkflowNames = useMemo(
    () =>
      Object.fromEntries(
        runningWorkflowDetails
          .filter((item) => item.waitingWorkflowName)
          .map((item) => [item.deviceId.toLocaleLowerCase(), item.waitingWorkflowName!]),
      ),
    [runningWorkflowDetails],
  )
  const activeGracefulStopDeviceIds = useMemo(() => {
    const runningDeviceIdSet = new Set(runningWorkflowDeviceIds)
    return gracefulStopDeviceIds.filter((deviceId) => runningDeviceIdSet.has(deviceId))
  }, [gracefulStopDeviceIds, runningWorkflowDeviceIds])
  const workflowOptions = useMemo(() => getGroupedWorkflowOptions(workflows, folders, true), [workflows, folders])
  const isAutoLoginWorkflow = checkAutoLoginWorkflow(selectedWorkflowId, workflows)

  const togglePinned = () => {
    const nextPinned = !pinned
    setPinned(nextPinned)
    if (nextPinned) setPopoverOpen(true)
  }

  const runSelectedWorkflow = async () => {
    if (!selectedWorkflowId || selectedDevices.length === 0) return
    let loginOptions: ReturnType<typeof getLoginRunOptions>
    try {
      const values = await workflowForm.validateFields()
      loginOptions = getLoginRunOptions(values, isAutoLoginWorkflow)
    } catch (error) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form: workflowForm, scrollBody: workflowRunBodyRef.current })
        return
      }
      notiError(error)
      return
    }
    const workflowId = selectedWorkflowId
    const targetDeviceIds = [...selectedDevices]
    //Tắt tick chọn thiết bị để tránh người dùng bấm chạy luồng nhiều lần trên cùng 1 thiết bị
    onSelectedDevicesChange([])
    const workflowName = workflows.find((item) => item.id === workflowId)?.name || 'Luồng chưa lưu'
    setStartingWorkflowDeviceIds((current) => [...new Set([...current, ...targetDeviceIds])])
    setStartingWorkflowNames((current) => ({
      ...current,
      ...Object.fromEntries(targetDeviceIds.map((deviceId) => [deviceId.toLocaleLowerCase(), workflowName])),
    }))
    setWorkflowOpen(false)
    setSelectedWorkflowId(undefined)
    workflowForm.resetFields()
    try {
      if (!isAutoLoginWorkflow) await registerRegPhoneRunNowDevices(targetDeviceIds).unwrap()
      let requestError: unknown = null
      const results = isAutoLoginWorkflow
        ? [await runWorkflow({ deviceIds: targetDeviceIds, workflowId, runMode: 'parallel', ...loginOptions }).unwrap()]
        : (
            await Promise.allSettled(
              targetDeviceIds.map(async (deviceId) => {
                try {
                  return await runWorkflow({ deviceIds: [deviceId], workflowId, runMode: 'sequential' }).unwrap()
                } finally {
                  setStartingWorkflowDeviceIds((current) => current.filter((id) => id !== deviceId))
                  setStartingWorkflowNames((current) => {
                    const next = { ...current }
                    delete next[deviceId.toLocaleLowerCase()]
                    return next
                  })
                }
              }),
            )
          ).flatMap((result) => {
            if (result.status === 'fulfilled') return [result.value]
            requestError ??= result.reason
            return []
          })
      const successfulCount = results.flatMap((result) => result.results).filter((item) => item.success).length
      if (requestError) notiError(requestError, 'Chạy luồng thất bại trên một số thiết bị')
      if (successfulCount > 0) {
        message.success(`Đã chạy workflow thành công trên ${successfulCount}/${targetDeviceIds.length} thiết bị`)
      }
    } catch (error) {
      notiError(error, 'Chạy luồng thất bại')
    } finally {
      setStartingWorkflowDeviceIds((current) => current.filter((deviceId) => !targetDeviceIds.includes(deviceId)))
      setStartingWorkflowNames((current) => {
        const next = { ...current }
        targetDeviceIds.forEach((deviceId) => {
          delete next[deviceId.toLocaleLowerCase()]
        })
        return next
      })
    }
  }

  const stopSelectedWorkflows = async (afterCurrentCycle: boolean) => {
    const action = afterCurrentCycle ? 'stop-after' : 'stop'
    const runningDeviceIdSet = new Set(runningWorkflowDeviceIds)
    const targetDeviceIds = [...new Set(selectedDevices)].filter((deviceId) => runningDeviceIdSet.has(deviceId))
    if (targetDeviceIds.length === 0 || !beginBulkWorkflowAction(action)) return
    setActionLoading(action)
    try {
      const results = await Promise.all(
        targetDeviceIds.map((deviceId) => (afterCurrentCycle ? stopWorkflowAfterCycle(deviceId) : stopWorkflow(deviceId)).unwrap()),
      )
      const acceptedIds = new Set(targetDeviceIds.filter((_, index) => results[index]?.success).map((id) => id.toLocaleLowerCase()))
      setStartingWorkflowDeviceIds((current) => current.filter((id) => !acceptedIds.has(id.toLocaleLowerCase())))
      setStartingWorkflowNames((current) => Object.fromEntries(Object.entries(current).filter(([id]) => !acceptedIds.has(id))))
      const successfulCount = results.filter((result) => result.success).length
      showBulkWorkflowActionResult(action, successfulCount, targetDeviceIds.length)
    } catch (error) {
      notiError(error, afterCurrentCycle ? 'Không thể dừng sau lượt hiện tại' : 'Dừng luồng thất bại')
    } finally {
      endBulkWorkflowAction(action)
      setActionLoading(null)
    }
  }

  const continueSelectedWorkflows = async () => {
    if (selectedDevices.length === 0) return
    const targetDeviceIds = [...selectedDevices]
    setActionLoading('continue')
    try {
      const results = await Promise.all(targetDeviceIds.map((deviceId) => continueWorkflowAfterCycle(deviceId).unwrap()))
      const continuedDeviceIds = targetDeviceIds.filter((_, index) => results[index]?.success)
      const continuedCount = continuedDeviceIds.length
      message.success(`Đã gửi thao tác tới ${continuedCount}/${targetDeviceIds.length} thiết bị`)
    } catch (error) {
      notiError(error, 'Tiếp tục luồng thất bại')
    } finally {
      setActionLoading(null)
    }
  }

  const content = (
    <div className="max-h-[calc(100vh-32px)] w-[min(480px,calc(100vw-32px))] overflow-y-auto bg-white">
      <div className="flex items-center gap-3 rounded-t-xl border-b border-[#AAD6FF] bg-[#EAF5FF] px-4 py-3">
        <img src={IMAGES.logo} alt="H2 PHONE" className="h-12 w-12 rounded-xl object-cover" />
        <div className="min-w-0 flex-1">
          <div className="font-bold text-[var(--theme-primary)]">H2 PHONE</div>
          <div className="truncate text-xs text-[var(--text-tertiary)]">Trung tâm điều khiển thiết bị</div>
        </div>
        <Tooltip title={pinned ? 'Bỏ ghim' : 'Ghim trung tâm điều khiển'}>
          <button
            type="button"
            aria-label={pinned ? 'Bỏ ghim trung tâm điều khiển' : 'Ghim trung tâm điều khiển'}
            aria-pressed={pinned}
            onClick={togglePinned}
            className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-lg border transition ${pinned ? 'border-blue-600 bg-blue-600 text-white shadow-sm' : 'border-[#AAD6FF] bg-white text-blue-600 hover:border-blue-500 hover:bg-blue-50'}`}
          >
            <PushpinOutlined className={pinned ? '-rotate-45' : ''} />
          </button>
        </Tooltip>
      </div>

      <div className="px-3 pb-3">
        <div className="grid grid-cols-3 border-b border-[#AAD6FF] text-sm text-[var(--text-secondary)]">
          <TabButton
            active={centerTab === 'devices'}
            onClick={() => setCenterTab('devices')}
            icon={<MdOutlinePhoneIphone className="text-base" />}
            label="Thiết bị"
          />
          <TabButton
            active={centerTab === 'settings'}
            onClick={() => setCenterTab('settings')}
            icon={<SettingOutlined />}
            label="Cài đặt"
          />
          <TabButton active={centerTab === 'version'} onClick={() => setCenterTab('version')} icon={<CrownOutlined />} label="Phiên bản" />
        </div>

        {centerTab === 'devices' && (
          <DevicesTab
            devices={devices}
            selectedDevices={selectedDevices}
            runningWorkflowDeviceIds={runningWorkflowDeviceIds}
            runningWorkflowNames={runningWorkflowNames}
            runningLoginDates={runningLoginDates}
            namedCycleRuleDeviceIds={namedCycleRuleDeviceIds}
            pendingImmediateStopDeviceIds={pendingImmediateStopDeviceIds}
            waitingWorkflowNames={waitingWorkflowNames}
            gracefulStopDeviceIds={activeGracefulStopDeviceIds}
            actionsOpen={actionsOpen}
            actionLoading={actionLoading}
            onSelectedDevicesChange={onSelectedDevicesChange}
            onActionsOpenChange={setActionsOpen}
            onRunWorkflow={() => setWorkflowOpen(true)}
            onStopNow={() => void stopSelectedWorkflows(false)}
            onStopAfterCycle={() => void stopSelectedWorkflows(true)}
            onContinue={() => void continueSelectedWorkflows()}
            onOpenAdb={() => onOpenAdb(selectedDevices)}
            onOpenLogs={() => onOpenLogs(selectedDevices)}
          />
        )}
        {centerTab === 'settings' && <SettingsTab value={value} onChange={onChange} />}
        {centerTab === 'version' && <VersionTab />}
      </div>
    </div>
  )

  return (
    <>
      <Popover
        rootClassName="device-mirror-control-center"
        trigger="click"
        placement="bottomRight"
        open={popoverOpen}
        onOpenChange={(nextOpen) => {
          if (!nextOpen && pinned) return
          if (nextOpen) setCenterTab('devices')
          setPopoverOpen(nextOpen)
        }}
        content={content}
        styles={{ body: { padding: 0, overflow: 'hidden', borderRadius: 12 } }}
      >
        <button
          type="button"
          aria-label="Mở trung tâm điều khiển"
          className="flex h-14 w-14 items-center justify-center overflow-hidden rounded-2xl border-2 border-[#AAD6FF] bg-white shadow-[0_8px_20px_rgba(37,99,235,0.3)] transition hover:-translate-y-0.5 hover:border-blue-500"
        >
          <img src={IMAGES.logo} alt="H2 PHONE" className="h-full w-full object-cover" />
        </button>
      </Popover>

      <WorkflowRunModal
        open={workflowOpen}
        form={workflowForm}
        deviceIds={selectedDevices}
        workflowId={selectedWorkflowId}
        workflowOptions={workflowOptions}
        isAutoLoginWorkflow={isAutoLoginWorkflow}
        scrollBodyRef={workflowRunBodyRef}
        loading={workflowsLoading || foldersLoading}
        running={actionLoading === 'run'}
        onWorkflowChange={setSelectedWorkflowId}
        onRun={() => void runSelectedWorkflow()}
        onClose={() => {
          setWorkflowOpen(false)
          setSelectedWorkflowId(undefined)
          workflowForm.resetFields()
        }}
      />
    </>
  )
}

function TabButton({ active, onClick, icon, label }: { active: boolean; onClick: () => void; icon: React.ReactNode; label: string }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={`flex items-center justify-center gap-2 border-b-2 px-2 py-3.5 font-semibold transition ${active ? 'border-blue-600 text-blue-600' : 'border-transparent hover:bg-blue-50 hover:text-blue-600'}`}
    >
      <span className="flex text-base">{icon}</span> {label}
    </button>
  )
}
