import ActionButton from '@/components/ActionButton'
import PageSectionHeader from '@/components/PageSectionHeader'
import Badge from '@/components/Badge'
import {
  AppstoreOutlined,
  CodeOutlined,
  PauseCircleOutlined,
  PlayCircleOutlined,
  ReloadOutlined,
  StopOutlined,
} from '@ant-design/icons'
import { Form, message } from 'antd'
import { useCallback, useMemo, useRef, useState } from 'react'
import type { DeviceActionLoading, DeviceModel, DeviceModelWithRealtime } from '@/types/devices.types'
import DeviceTable from './_components/DeviceTable'
import DeviceRandomModal from './_components/DeviceRandomModal'
import DeviceWorkflowLogDrawer from './_components/DeviceWorkflowLogDrawer'
import DeviceCommandModal from './_components/DeviceCommandModal'
import WorkflowRunModal from './_components/WorkflowRunModal'
import { useGetCarriersQuery, useGetCountriesQuery, useOpenAdbCmdMutation } from '@/services/options.service'
import { useDeleteOfflineDeviceMutation, useGetDeviceConfigQuery, useGetDevicesQuery } from '@/services/devices.service'
import {
  useGetRunningWorkflowsQuery,
  useGetPendingStopAfterCycleWorkflowsQuery,
  useGetWorkflowsQuery,
  useGetWorkflowFoldersQuery,
  useRunWorkflowMutation,
  useStopWorkflowAfterCycleMutation,
  useContinueWorkflowAfterCycleMutation,
  useStopWorkflowMutation,
} from '@/services/workFlow.service'
import { getDeviceKey } from './helper'
import { notiError } from '@/utils/notiError'
import { getGroupedWorkflowOptions } from '@/utils/workflowOptions'
import { getLoginRunOptions, isAutoLoginWorkflow as checkAutoLoginWorkflow } from '@/utils/workflowLogin'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import {
  beginBulkWorkflowAction,
  endBulkWorkflowAction,
  showBulkWorkflowActionResult,
  type BulkWorkflowAction,
} from '@/utils/bulkWorkflowAction'
import './device.css'

export default function DevicePage() {
  const [workflowForm] = Form.useForm()
  const workflowRunBodyRef = useRef<HTMLDivElement | null>(null)
  const deviceActionsInFlightRef = useRef(new Set<string>())
  const [selectedDeviceId, setSelectedDeviceId] = useState('')
  const [selectedDeviceIds, setSelectedDeviceIds] = useState<string[]>([])
  const [selectedCountryCode, setSelectedCountryCode] = useState<string | undefined>()

  const [randomLoading, setRandomLoading] = useState(false)
  const [changeLoading, setChangeLoading] = useState(false)
  const [startingWorkflowDeviceIds, setStartingWorkflowDeviceIds] = useState<string[]>([])
  const [logDeviceId, setLogDeviceId] = useState('')

  const [randomInfo, setRandomInfo] = useState<DeviceModel | null>(null)
  const [open, setOpen] = useState(false)

  const [workflowModalOpen, setWorkflowModalOpen] = useState(false)
  const [commandDrawerOpen, setCommandDrawerOpen] = useState(false)
  const [workflowTargetDeviceIds, setWorkflowTargetDeviceIds] = useState<string[]>([])
  const [bulkAction, setBulkAction] = useState<DeviceActionLoading>(null)
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()

  const { data: devices = [], isLoading: isLoadingDevices, isFetching: isFetchingDevices, refetch: refetchDevices } = useGetDevicesQuery()

  const { data: countries = [], isLoading: isLoadingCountries } = useGetCountriesQuery(undefined, { skip: !open })
  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery(undefined, { skip: !workflowModalOpen })
  const { data: folders = [], isLoading: isLoadingFolders } = useGetWorkflowFoldersQuery(undefined, { skip: !workflowModalOpen })
  const { data: serverRunningDeviceIds = [], refetch: refetchRunningWorkflows } = useGetRunningWorkflowsQuery(undefined, {
    pollingInterval: 2000,
    skipPollingIfUnfocused: true,
  })
  const { data: gracefulStopDeviceIds = [] } = useGetPendingStopAfterCycleWorkflowsQuery(undefined, {
    pollingInterval: 2000,
    skipPollingIfUnfocused: true,
  })

  const [runWorkflow] = useRunWorkflowMutation()
  const [stopWorkflow, { isLoading: isStoppingWorkflow }] = useStopWorkflowMutation()
  const [stopWorkflowAfterCycle, { isLoading: isStoppingWorkflowAfterCycle }] = useStopWorkflowAfterCycleMutation()
  const [continueWorkflowAfterCycle, { isLoading: isContinuingWorkflow }] = useContinueWorkflowAfterCycleMutation()
  const [deleteOfflineDevice] = useDeleteOfflineDeviceMutation()
  const [openAdbCmd, { isLoading: openingAdbCmd }] = useOpenAdbCmdMutation()
  const { confirmDelete } = useDeleteConfirmAction()

  const {
    data: savedConfig,
    isLoading: isLoadingConfig,
    isFetching: isFetchingConfig,
  } = useGetDeviceConfigQuery(selectedDeviceId, {
    skip: !open || !selectedDeviceId,
  })

  const { data: carriers = [], isLoading: isLoadingCarriers } = useGetCarriersQuery(selectedCountryCode, {
    skip: !open || !selectedCountryCode,
  })

  const selectedDevice = useMemo(
    () => devices.find((device: DeviceModelWithRealtime) => getDeviceKey(device) === selectedDeviceId) || null,
    [devices, selectedDeviceId],
  )

  const loading = isLoadingDevices
  const optionLoading = isLoadingCountries || isLoadingCarriers || isLoadingConfig || isFetchingConfig
  const runningWorkflowDeviceIds = useMemo(() => {
    return [...new Set([...serverRunningDeviceIds, ...startingWorkflowDeviceIds])]
  }, [serverRunningDeviceIds, startingWorkflowDeviceIds])

  const activeGracefulStopDeviceIds = useMemo(() => {
    const runningDeviceIdSet = new Set(runningWorkflowDeviceIds)
    return gracefulStopDeviceIds.filter((deviceId) => runningDeviceIdSet.has(deviceId))
  }, [gracefulStopDeviceIds, runningWorkflowDeviceIds])

  const workflowOptions = useMemo(() => {
    return getGroupedWorkflowOptions(workflows, folders, true)
  }, [workflows, folders])
  const isAutoLoginWorkflow = checkAutoLoginWorkflow(selectedWorkflowId, workflows)

  const handleOpenRandom = useCallback((device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)

    setSelectedDeviceId(deviceId)
    setRandomInfo(null)
    setOpen(true)
  }, [])

  const handleOpenWorkflowModal = useCallback((device: DeviceModelWithRealtime) => {
    setWorkflowTargetDeviceIds([getDeviceKey(device)].filter(Boolean))
    setSelectedWorkflowId(undefined)
    setWorkflowModalOpen(true)
  }, [])

  const handleOpenBulkWorkflowModal = useCallback(() => {
    if (selectedDeviceIds.length === 0) return

    setWorkflowTargetDeviceIds(selectedDeviceIds)
    setSelectedWorkflowId(undefined)
    setWorkflowModalOpen(true)
  }, [selectedDeviceIds])

  const handleCloseWorkflowModal = useCallback(() => {
    setWorkflowModalOpen(false)
    setSelectedWorkflowId(undefined)
    setWorkflowTargetDeviceIds([])
    workflowForm.resetFields()
  }, [workflowForm])

  const handleRunWorkflow = async () => {
    if (workflowTargetDeviceIds.length === 0) {
      message.error('Thiếu thiết bị')
      return
    }

    try {
      await workflowForm.validateFields()
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form: workflowForm, scrollBody: workflowRunBodyRef.current })
        return
      }

      notiError(error)
      return
    }

    if (!selectedWorkflowId) return

    const workflowId = selectedWorkflowId
    const loginOptions = getLoginRunOptions(workflowForm.getFieldsValue(), isAutoLoginWorkflow)
    const targetDeviceIds = [...workflowTargetDeviceIds]

    setStartingWorkflowDeviceIds((current) => [...new Set([...current, ...targetDeviceIds])])

    // Đóng modal chọn workflow ngay khi người dùng bấm Chạy.
    handleCloseWorkflowModal()

    try {
      const results = isAutoLoginWorkflow
        ? [await runWorkflow({ deviceIds: targetDeviceIds, workflowId, runMode: 'parallel', ...loginOptions }).unwrap()]
        : await Promise.all(targetDeviceIds.map((deviceId) => runWorkflow({ deviceIds: [deviceId], workflowId, runMode: 'sequential' }).unwrap()))

      // The stop action already reports its result. Do not show a second
      // notification when the original long-running request resolves.
      if (!results.every((result) => result?.stopped)) {
        message.success(`Đã chạy luồng trên ${targetDeviceIds.length} thiết bị`)
      }
    } catch (error: any) {
      notiError(error, 'Chạy luồng thất bại')
    } finally {
      setStartingWorkflowDeviceIds((current) => current.filter((id) => !targetDeviceIds.includes(id)))
      refetchRunningWorkflows()
    }
  }

  const handleOpenLogs = useCallback((device: DeviceModelWithRealtime) => {
    setLogDeviceId(getDeviceKey(device))
  }, [])

  const handleStopWorkflow = useCallback(async (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId || deviceActionsInFlightRef.current.has(deviceId)) return

    deviceActionsInFlightRef.current.add(deviceId)
    try {
      const result = await stopWorkflow(deviceId).unwrap()
      if (result.success) message.info(result.message)
      else message.warning(result.message)
      refetchRunningWorkflows()
    } catch (error: any) {
      notiError(error, 'Dừng luồng thất bại')
    } finally {
      deviceActionsInFlightRef.current.delete(deviceId)
    }
  }, [refetchRunningWorkflows, stopWorkflow])

  const handleStopWorkflowAfterCycle = useCallback(async (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId) return

    try {
      const result = await stopWorkflowAfterCycle(deviceId).unwrap()
      if (result.success) {
        message.info(result.message)
      } else message.warning(result.message)
    } catch (error: any) {
      notiError(error, 'Yêu cầu dừng vòng lặp thất bại')
    }
  }, [stopWorkflowAfterCycle])

  const handleContinueWorkflow = useCallback(async (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId) return

    try {
      const result = await continueWorkflowAfterCycle(deviceId).unwrap()
      if (result.success) {
        message.success(result.message)
      } else message.warning(result.message)
    } catch (error: any) {
      notiError(error, 'Hủy yêu cầu dừng workflow thất bại')
    }
  }, [continueWorkflowAfterCycle])

  const handleDeleteDevice = useCallback((device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId) return

    confirmDelete({
      title: 'Xoá thiết bị offline?',
      description: `Thiết bị ${device.model || device.Model || deviceId} sẽ bị xoá khỏi danh sách.`,
      confirmText: 'Xoá thiết bị',
      onConfirm: async () => {
        await deleteOfflineDevice(deviceId).unwrap()
        setSelectedDeviceIds((current) => current.filter((id) => id !== deviceId))
        message.success('Đã xoá thiết bị offline')
      },
    })
  }, [confirmDelete, deleteOfflineDevice])

  const runBulkAction = async (action: BulkWorkflowAction) => {
    const selectedTargets = [...new Set(selectedDeviceIds)]
    const runningDeviceIdSet = new Set(runningWorkflowDeviceIds)
    const targetDeviceIds = action === 'stop' || action === 'stop-after'
      ? selectedTargets.filter((deviceId) => runningDeviceIdSet.has(deviceId))
      : selectedTargets
    if (targetDeviceIds.length === 0 || !beginBulkWorkflowAction(action)) return

    setBulkAction(action)

    try {
      const results = await Promise.all(
        targetDeviceIds.map((deviceId) => {
          if (action === 'stop') return stopWorkflow(deviceId).unwrap()
          if (action === 'stop-after') return stopWorkflowAfterCycle(deviceId).unwrap()
          return continueWorkflowAfterCycle(deviceId).unwrap()
        }),
      )

      const successfulIds = targetDeviceIds.filter((_, index) => results[index]?.success)

      showBulkWorkflowActionResult(action, successfulIds.length, targetDeviceIds.length)
      refetchRunningWorkflows()
    } catch (error: any) {
      notiError(error, 'Thao tác hàng loạt thất bại')
    } finally {
      endBulkWorkflowAction(action)
      setBulkAction(null)
    }
  }

  const handleCloseModal = useCallback(() => {
    setRandomLoading(false)
    setChangeLoading(false)
    setOpen(false)
  }, [])

  const handleCountryChange = useCallback((countryCode?: string) => {
    setSelectedCountryCode(countryCode)
  }, [])

  return (
    <div className="device-page space-y-5">
      <PageSectionHeader
        icon={<AppstoreOutlined />}
        title="Tạo và thay đổi thông tin thiết bị"
        description="Tải danh sách thiết bị, tạo hoặc thay đổi thông tin ngẫu nhiên và chạy luồng trên từng thiết bị."
      />

      <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <div className="flex flex-col gap-3 border-b border-slate-100 pb-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <div className="font-bold text-[var(--text-primary)]">Thao tác trên thiết bị đã chọn</div>
            <div className="mt-1 text-sm text-[var(--text-tertiary)]">Các yêu cầu được gửi đồng thời tới từng thiết bị.</div>
          </div>

          <Badge tone={selectedDeviceIds.length ? 'blue' : 'default'}>{selectedDeviceIds.length} thiết bị</Badge>
        </div>

        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-wrap gap-3">
            <ActionButton
              icon={<PlayCircleOutlined />}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={handleOpenBulkWorkflowModal}
            >
              Chạy luồng
            </ActionButton>
            <ActionButton
              variant="warning"
              icon={<PauseCircleOutlined />}
              loading={bulkAction === 'stop-after'}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => runBulkAction('stop-after')}
            >
              Dừng sau lượt hiện tại
            </ActionButton>
            <ActionButton
              variant="success"
              icon={<PlayCircleOutlined />}
              loading={bulkAction === 'continue'}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => runBulkAction('continue')}
            >
              Tiếp tục
            </ActionButton>
            <ActionButton
              variant="danger"
              icon={<StopOutlined />}
              loading={bulkAction === 'stop'}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => runBulkAction('stop')}
            >
              Dừng ngay
            </ActionButton>
            <ActionButton
              variant="secondary"
              icon={<CodeOutlined />}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => setCommandDrawerOpen(true)}
            >
              Lệnh ADB
            </ActionButton>
            <ActionButton
              variant="secondary"
              icon={<CodeOutlined />}
              loading={openingAdbCmd}
              onClick={() => {
                void openAdbCmd()
                  .unwrap()
                  .then(() => message.success('Đã mở CMD tại thư mục ADB'))
                  .catch((error) => notiError(error, 'Không thể mở CMD'))
              }}
            >
              Mở CMD
            </ActionButton>
          </div>

          <ActionButton icon={<ReloadOutlined />} loading={isFetchingDevices} onClick={() => refetchDevices()} className="w-full shrink-0 sm:w-auto">
            Tải thiết bị
          </ActionButton>
        </div>
      </section>

      <DeviceTable
        devices={devices}
        loading={loading}
        randomLoading={randomLoading}
        selectedDevice={selectedDevice}
        selectedDeviceIds={selectedDeviceIds}
        onSelectedDeviceIdsChange={setSelectedDeviceIds}
        actionLoading={
          isStoppingWorkflow
            ? 'stop'
            : isStoppingWorkflowAfterCycle
              ? 'stop-after'
              : isContinuingWorkflow
                ? 'continue'
                : null
        }
        gracefulStopDeviceIds={activeGracefulStopDeviceIds}
        runningWorkflowDeviceIds={runningWorkflowDeviceIds}
        onOpenRandom={handleOpenRandom}
        onOpenWorkflow={handleOpenWorkflowModal}
        onOpenLogs={handleOpenLogs}
        onStopWorkflow={handleStopWorkflow}
        onStopWorkflowAfterCycle={handleStopWorkflowAfterCycle}
        onContinueWorkflow={handleContinueWorkflow}
        onDelete={handleDeleteDevice}
      />

      <DeviceWorkflowLogDrawer open={!!logDeviceId} deviceId={logDeviceId} onClose={() => setLogDeviceId('')} />
      <DeviceCommandModal open={commandDrawerOpen} deviceIds={selectedDeviceIds} onClose={() => setCommandDrawerOpen(false)} />

      {open && (
        <DeviceRandomModal
          open
          selectedDevice={selectedDevice}
          selectedDeviceId={selectedDeviceId}
          savedConfig={savedConfig}
          randomInfo={randomInfo}
          countries={countries}
          carriers={carriers}
          randomLoading={randomLoading}
          changeLoading={changeLoading}
          optionLoading={optionLoading}
          onClose={handleCloseModal}
          onRandomLoadingChange={setRandomLoading}
          onChangeLoadingChange={setChangeLoading}
          onRandomInfoChange={setRandomInfo}
          onCountryChange={handleCountryChange}
        />
      )}

      <WorkflowRunModal
        open={workflowModalOpen}
        form={workflowForm}
        deviceIds={workflowTargetDeviceIds}
        workflowId={selectedWorkflowId}
        workflowOptions={workflowOptions}
        isAutoLoginWorkflow={isAutoLoginWorkflow}
        scrollBodyRef={workflowRunBodyRef}
        loading={isLoadingWorkflows || isLoadingFolders}
        onWorkflowChange={setSelectedWorkflowId}
        onRun={() => void handleRunWorkflow()}
        onClose={handleCloseWorkflowModal}
      />
    </div>
  )
}
