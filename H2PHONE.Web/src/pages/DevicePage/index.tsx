import GradientButton from '@/components/GradientButton'
import PageSectionHeader from '@/components/PageSectionHeader'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import {
  AppstoreOutlined,
  CloseOutlined,
  CodeOutlined,
  PauseCircleOutlined,
  PlayCircleOutlined,
  ReloadOutlined,
  StopOutlined,
} from '@ant-design/icons'
import { Form, Modal, message } from 'antd'
import { useMemo, useState } from 'react'
import type { DeviceModel, DeviceModelWithRealtime } from '@/types/devices.types'
import DeviceTable from './_components/DeviceTable'
import DeviceRandomModal from './_components/DeviceRandomModal'
import DeviceWorkflowLogDrawer from './_components/DeviceWorkflowLogDrawer'
import DeviceCommandDrawer from './_components/DeviceCommandDrawer'
import { useGetCarriersQuery, useGetCountriesQuery } from '@/services/options.service'
import { useGetDeviceConfigQuery, useGetDevicesQuery } from '@/services/devices.service'
import {
  useGetRunningWorkflowsQuery,
  useGetWorkflowsQuery,
  useRunWorkflowMutation,
  useStopWorkflowAfterCycleMutation,
  useContinueWorkflowAfterCycleMutation,
  useStopWorkflowMutation,
} from '@/services/workFlow.service'
import { getDeviceKey } from './helper'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import './device.css'

export default function DevicePage() {
  const [workflowForm] = Form.useForm()
  const [selectedDeviceId, setSelectedDeviceId] = useState('')
  const [selectedDeviceIds, setSelectedDeviceIds] = useState<string[]>([])
  const [selectedCountryCode, setSelectedCountryCode] = useState<string | undefined>()

  const [randomLoading, setRandomLoading] = useState(false)
  const [changeLoading, setChangeLoading] = useState(false)
  const [startingWorkflowDeviceIds, setStartingWorkflowDeviceIds] = useState<string[]>([])
  const [gracefulStopDeviceIds, setGracefulStopDeviceIds] = useState<string[]>([])
  const [logDeviceId, setLogDeviceId] = useState('')

  const [randomInfo, setRandomInfo] = useState<DeviceModel | null>(null)
  const [open, setOpen] = useState(false)

  const [workflowModalOpen, setWorkflowModalOpen] = useState(false)
  const [commandDrawerOpen, setCommandDrawerOpen] = useState(false)
  const [workflowTargetDeviceIds, setWorkflowTargetDeviceIds] = useState<string[]>([])
  const [bulkAction, setBulkAction] = useState<'stop' | 'graceful-stop' | 'continue' | null>(null)
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()

  const { data: devices = [], isLoading: isLoadingDevices, isFetching: isFetchingDevices, refetch: refetchDevices } = useGetDevicesQuery()

  const { data: countries = [], isLoading: isLoadingCountries } = useGetCountriesQuery()
  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery()
  const { data: serverRunningDeviceIds = [], refetch: refetchRunningWorkflows } = useGetRunningWorkflowsQuery(undefined, {
    pollingInterval: 2000,
    refetchOnMountOrArgChange: true,
  })

  const [runWorkflow] = useRunWorkflowMutation()
  const [stopWorkflow, { isLoading: isStoppingWorkflow }] = useStopWorkflowMutation()
  const [stopWorkflowAfterCycle, { isLoading: isStoppingWorkflowAfterCycle }] = useStopWorkflowAfterCycleMutation()
  const [continueWorkflowAfterCycle, { isLoading: isContinuingWorkflow }] = useContinueWorkflowAfterCycleMutation()

  const {
    data: savedConfig,
    isLoading: isLoadingConfig,
    isFetching: isFetchingConfig,
  } = useGetDeviceConfigQuery(selectedDeviceId, {
    skip: !open || !selectedDeviceId,
  })

  const { data: carriers = [], isLoading: isLoadingCarriers } = useGetCarriersQuery(selectedCountryCode, {
    skip: !selectedCountryCode,
  })

  const selectedDevice = devices.find((device: DeviceModelWithRealtime) => getDeviceKey(device) === selectedDeviceId) || null

  const loading = isLoadingDevices || isFetchingDevices
  const optionLoading = isLoadingCountries || isLoadingCarriers || isLoadingConfig || isFetchingConfig
  const runningWorkflowDeviceIds = useMemo(() => {
    return [...new Set([...serverRunningDeviceIds, ...startingWorkflowDeviceIds])]
  }, [serverRunningDeviceIds, startingWorkflowDeviceIds])

  const workflowOptions = useMemo(() => {
    return workflows.map((item) => ({
      label: item.name,
      value: item.id,
    }))
  }, [workflows])

  const handleOpenRandom = (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)

    setSelectedDeviceId(deviceId)
    setRandomInfo(null)
    setOpen(true)
  }

  const handleOpenWorkflowModal = (device: DeviceModelWithRealtime) => {
    setWorkflowTargetDeviceIds([getDeviceKey(device)].filter(Boolean))
    setSelectedWorkflowId(undefined)
    setWorkflowModalOpen(true)
  }

  const handleOpenBulkWorkflowModal = () => {
    if (selectedDeviceIds.length === 0) return

    setWorkflowTargetDeviceIds(selectedDeviceIds)
    setSelectedWorkflowId(undefined)
    setWorkflowModalOpen(true)
  }

  const handleCloseWorkflowModal = () => {
    setWorkflowModalOpen(false)
    setSelectedWorkflowId(undefined)
    setWorkflowTargetDeviceIds([])
    workflowForm.resetFields()
  }

  const handleRunWorkflow = async () => {
    if (workflowTargetDeviceIds.length === 0) {
      message.error('Thiếu thiết bị')
      return
    }

    try {
      await workflowForm.validateFields()
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form: workflowForm })
        return
      }

      notiError(error)
      return
    }

    if (!selectedWorkflowId) return

    const workflowId = selectedWorkflowId
    const targetDeviceIds = [...workflowTargetDeviceIds]

    setStartingWorkflowDeviceIds((current) => [...new Set([...current, ...targetDeviceIds])])

    // Đóng modal chọn workflow ngay khi người dùng bấm Chạy.
    handleCloseWorkflowModal()

    try {
      const results = await Promise.all(
        targetDeviceIds.map((deviceId) => runWorkflow({ deviceIds: [deviceId], workflowId, runMode: 'sequential' }).unwrap()),
      )

      if (results.every((result) => result?.stopped)) message.info('Đã dừng luồng chạy trên các thiết bị đã chọn')
      else message.success(`Đã chạy luồng trên ${targetDeviceIds.length} thiết bị`)
    } catch (error: any) {
      notiError(error, 'Chạy luồng thất bại')
    } finally {
      setStartingWorkflowDeviceIds((current) => current.filter((id) => !targetDeviceIds.includes(id)))
      refetchRunningWorkflows()
    }
  }

  const handleOpenLogs = (device: DeviceModelWithRealtime) => {
    setLogDeviceId(getDeviceKey(device))
  }

  const handleStopWorkflow = async (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId) return

    try {
      const result = await stopWorkflow(deviceId).unwrap()
      if (result.success) message.info(result.message)
      else message.warning(result.message)
      refetchRunningWorkflows()
    } catch (error: any) {
      notiError(error, 'Dừng luồng thất bại')
    }
  }

  const handleStopWorkflowAfterCycle = async (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId) return

    try {
      const result = await stopWorkflowAfterCycle(deviceId).unwrap()
      if (result.success) {
        setGracefulStopDeviceIds((current) => [...new Set([...current, deviceId])])
        message.info(result.message)
      } else message.warning(result.message)
    } catch (error: any) {
      notiError(error, 'Yêu cầu dừng vòng lặp thất bại')
    }
  }

  const handleContinueWorkflow = async (device: DeviceModelWithRealtime) => {
    const deviceId = getDeviceKey(device)
    if (!deviceId) return

    try {
      const result = await continueWorkflowAfterCycle(deviceId).unwrap()
      if (result.success) {
        setGracefulStopDeviceIds((current) => current.filter((id) => id !== deviceId))
        message.success(result.message)
      } else message.warning(result.message)
    } catch (error: any) {
      notiError(error, 'Hủy yêu cầu dừng workflow thất bại')
    }
  }

  const runBulkAction = async (action: 'stop' | 'graceful-stop' | 'continue') => {
    if (selectedDeviceIds.length === 0) return

    const targetDeviceIds = [...selectedDeviceIds]
    setBulkAction(action)

    try {
      const results = await Promise.all(
        targetDeviceIds.map((deviceId) => {
          if (action === 'stop') return stopWorkflow(deviceId).unwrap()
          if (action === 'graceful-stop') return stopWorkflowAfterCycle(deviceId).unwrap()
          return continueWorkflowAfterCycle(deviceId).unwrap()
        }),
      )

      const successfulIds = targetDeviceIds.filter((_, index) => results[index]?.success)

      if (action === 'graceful-stop') {
        setGracefulStopDeviceIds((current) => [...new Set([...current, ...successfulIds])])
      } else if (action === 'continue') {
        setGracefulStopDeviceIds((current) => current.filter((id) => !successfulIds.includes(id)))
      }

      message.success(`Đã gửi thao tác tới ${successfulIds.length}/${targetDeviceIds.length} thiết bị`)
      refetchRunningWorkflows()
    } catch (error: any) {
      notiError(error, 'Thao tác hàng loạt thất bại')
    } finally {
      setBulkAction(null)
    }
  }

  const handleCloseModal = () => {
    setOpen(false)
  }

  const handleCountryChange = (countryCode?: string) => {
    setSelectedCountryCode(countryCode)
  }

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
            <GradientButton
              icon={<PlayCircleOutlined />}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={handleOpenBulkWorkflowModal}
            >
              Chạy luồng
            </GradientButton>
            <GradientButton
              variant="warning"
              icon={<PauseCircleOutlined />}
              loading={bulkAction === 'graceful-stop'}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => runBulkAction('graceful-stop')}
            >
              Dừng sau lượt hiện tại
            </GradientButton>
            <GradientButton
              variant="success"
              icon={<PlayCircleOutlined />}
              loading={bulkAction === 'continue'}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => runBulkAction('continue')}
            >
              Tiếp tục
            </GradientButton>
            <GradientButton
              variant="danger"
              icon={<StopOutlined />}
              loading={bulkAction === 'stop'}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => runBulkAction('stop')}
            >
              Dừng ngay
            </GradientButton>
            <GradientButton
              variant="secondary"
              icon={<CodeOutlined />}
              disabled={!selectedDeviceIds.length || !!bulkAction}
              onClick={() => setCommandDrawerOpen(true)}
            >
              ADB / Scrcpy
            </GradientButton>
          </div>

          <GradientButton
            icon={<ReloadOutlined />}
            loading={loading}
            onClick={() => refetchDevices()}
            className="w-full shrink-0 sm:w-auto"
          >
            Tải thiết bị
          </GradientButton>
        </div>
      </section>

      <DeviceTable
        devices={devices}
        loading={loading}
        randomLoading={randomLoading}
        selectedDevice={selectedDevice}
        selectedDeviceIds={selectedDeviceIds}
        onSelectedDeviceIdsChange={setSelectedDeviceIds}
        workflowStopping={isStoppingWorkflow}
        workflowGracefulStopping={isStoppingWorkflowAfterCycle || isContinuingWorkflow}
        gracefulStopDeviceIds={gracefulStopDeviceIds}
        runningWorkflowDeviceIds={runningWorkflowDeviceIds}
        onOpenRandom={handleOpenRandom}
        onOpenWorkflow={handleOpenWorkflowModal}
        onOpenLogs={handleOpenLogs}
        onStopWorkflow={handleStopWorkflow}
        onStopWorkflowAfterCycle={handleStopWorkflowAfterCycle}
        onContinueWorkflow={handleContinueWorkflow}
      />

      <DeviceWorkflowLogDrawer open={!!logDeviceId} deviceId={logDeviceId} onClose={() => setLogDeviceId('')} />
      <DeviceCommandDrawer open={commandDrawerOpen} deviceIds={selectedDeviceIds} onClose={() => setCommandDrawerOpen(false)} />

      <DeviceRandomModal
        open={open}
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

      <Modal
        rootClassName="workflow-run-modal"
        open={workflowModalOpen}
        onCancel={handleCloseWorkflowModal}
        width={620}
        centered
        destroyOnClose
        closable={false}
        title={
          <div className="border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5 py-4">
            <div className="flex items-center justify-between gap-4">
              <div className="flex min-w-0 items-center gap-3">
                <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-xl text-white shadow-lg shadow-blue-100">
                  <PlayCircleOutlined />
                </div>

                <div className="min-w-0">
                  <h3 className="m-0 truncate bg-gradient-to-r from-blue-700 to-sky-500 bg-clip-text text-lg font-bold text-transparent">
                    Chạy luồng
                  </h3>
                  <div className="mt-1 truncate text-sm font-normal text-slate-500">
                    {workflowTargetDeviceIds.length ? `${workflowTargetDeviceIds.length} thiết bị` : 'Chưa chọn thiết bị'}
                  </div>
                </div>
              </div>

              <button
                type="button"
                onClick={handleCloseWorkflowModal}
                aria-label="Đóng modal"
                className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#FEE4E2] text-[#D92D20] transition hover:bg-[#FECDCA]"
              >
                <CloseOutlined className="text-sm" />
              </button>
            </div>
          </div>
        }
        footer={
          <div className="flex flex-col gap-3 border-t border-[#AAD6FF] bg-white px-5 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF] sm:flex-row sm:items-center sm:justify-between">
            <div className="text-xs leading-5 text-slate-500">Chọn luồng đã lưu để chạy trên thiết bị này.</div>

            <div className="flex flex-wrap justify-end gap-2">
              <GradientButton
                variant="neutral"
                onClick={handleCloseWorkflowModal}
                className="border border-[#AAD6FF] hover:border-[#2350DB]"
              >
                Huỷ
              </GradientButton>
              <GradientButton
                variant="primary"
                icon={<PlayCircleOutlined />}
                disabled={!selectedWorkflowId || isLoadingWorkflows}
                onClick={handleRunWorkflow}
              >
                Chạy luồng
              </GradientButton>
            </div>
          </div>
        }
        styles={{
          header: { padding: 0, marginBottom: 0, borderBottom: 'none', background: 'transparent' },
          content: {
            padding: 0,
            overflow: 'hidden',
            borderRadius: 20,
            background: 'linear-gradient(169.83deg, #ffffff 0.21%, #e3f3ff 36.32%, #ffffff 80.97%)',
          },
          body: { padding: 0, background: 'transparent' },
          footer: { padding: 0, marginTop: 0, borderTop: 'none', background: 'transparent' },
        }}
      >
        <div className="bg-slate-50 px-5 py-5">
          <Form form={workflowForm} layout="vertical" className="workflow-run-form [&_.ant-form-item]:!mb-0 [&_.ant-select-single]:!h-10">
            <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <div className="flex items-center justify-between gap-3 border-b border-slate-100 pb-3">
                <div>
                  <div className="font-bold text-[var(--text-primary)]">Thông tin chạy</div>
                  <div className="mt-1 text-xs text-[var(--text-tertiary)]">Luồng sẽ chạy tuần tự trên thiết bị đã chọn.</div>
                </div>
                <Badge tone="blue">{workflowTargetDeviceIds.length} thiết bị</Badge>
              </div>

              <div className="rounded-xl border border-[#AAD6FF] bg-blue-50/50 px-4 py-3">
                <div className="text-xs text-[var(--text-tertiary)]">Thiết bị</div>
                <div className="mt-1 break-words font-semibold text-[var(--text-primary)]">
                  {workflowTargetDeviceIds.join(', ') || 'Không rõ'}
                </div>
              </div>

              <FloatingField
                name="workflowId"
                label="Luồng chạy"
                type="select"
                required
                rules={[{ required: true, message: 'Vui lòng chọn luồng chạy' }]}
                value={selectedWorkflowId}
                options={workflowOptions}
                onChange={(value) => setSelectedWorkflowId(value as string | undefined)}
                style={STYLES.DEFAULT}
                config={{ loading: isLoadingWorkflows, allowClear: true, select: { showSearch: true } }}
              />
            </section>
          </Form>
        </div>
      </Modal>
    </div>
  )
}
