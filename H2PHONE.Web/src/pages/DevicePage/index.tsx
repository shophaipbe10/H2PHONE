import GradientButton from '@/components/GradientButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import { AppstoreOutlined, CloseOutlined, PlayCircleOutlined, ReloadOutlined } from '@ant-design/icons'
import { Form, Modal, message } from 'antd'
import { useMemo, useState } from 'react'
import type { DeviceModel, DeviceModelWithRealtime } from '@/types/devices.types'
import DeviceTable from './_components/DeviceTable'
import DeviceRandomModal from './_components/DeviceRandomModal'
import DeviceWorkflowLogDrawer from './_components/DeviceWorkflowLogDrawer'
import { useGetCarriersQuery, useGetCountriesQuery } from '@/services/options.service'
import { useGetDeviceConfigQuery, useGetDevicesQuery } from '@/services/devices.service'
import {
  useGetRunningWorkflowsQuery,
  useGetWorkflowsQuery,
  useRunWorkflowMutation,
  useStopWorkflowMutation,
} from '@/services/workFlow.service'
import { getDeviceKey } from './helper'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import './device.css'

export default function DevicePage() {
  const [workflowForm] = Form.useForm()
  const [selectedDeviceId, setSelectedDeviceId] = useState('')
  const [selectedCountryCode, setSelectedCountryCode] = useState<string | undefined>()

  const [randomLoading, setRandomLoading] = useState(false)
  const [changeLoading, setChangeLoading] = useState(false)
  const [runningWorkflowDeviceId, setRunningWorkflowDeviceId] = useState('')
  const [logDeviceId, setLogDeviceId] = useState('')

  const [randomInfo, setRandomInfo] = useState<DeviceModel | null>(null)
  const [open, setOpen] = useState(false)

  const [workflowModalOpen, setWorkflowModalOpen] = useState(false)
  const [workflowDevice, setWorkflowDevice] = useState<DeviceModelWithRealtime | null>(null)
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()

  const { data: devices = [], isLoading: isLoadingDevices, isFetching: isFetchingDevices, refetch: refetchDevices } = useGetDevicesQuery()

  const { data: countries = [], isLoading: isLoadingCountries } = useGetCountriesQuery()
  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery()
  const { data: serverRunningDeviceIds = [], refetch: refetchRunningWorkflows } = useGetRunningWorkflowsQuery(undefined, {
    pollingInterval: 2000,
    refetchOnMountOrArgChange: true,
  })

  const [runWorkflow, { isLoading: isRunningWorkflow }] = useRunWorkflowMutation()
  const [stopWorkflow, { isLoading: isStoppingWorkflow }] = useStopWorkflowMutation()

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
    return [...new Set([...serverRunningDeviceIds, ...(runningWorkflowDeviceId ? [runningWorkflowDeviceId] : [])])]
  }, [runningWorkflowDeviceId, serverRunningDeviceIds])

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
    setWorkflowDevice(device)
    setSelectedWorkflowId(undefined)
    setWorkflowModalOpen(true)
  }

  const handleCloseWorkflowModal = () => {
    setWorkflowModalOpen(false)
    setWorkflowDevice(null)
    setSelectedWorkflowId(undefined)
    workflowForm.resetFields()
  }

  const handleRunWorkflow = async () => {
    if (!workflowDevice) {
      message.error('Thiếu thiết bị')
      return
    }

    const deviceId = getDeviceKey(workflowDevice)

    if (!deviceId) {
      message.error('Thiếu deviceId')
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

    setRunningWorkflowDeviceId(deviceId)

    // Đóng modal chọn workflow ngay khi người dùng bấm Chạy.
    handleCloseWorkflowModal()

    try {
      const result = await runWorkflow({
        deviceIds: [deviceId],
        workflowId,
        runMode: 'sequential',
      }).unwrap()

      if (result?.stopped) message.info(result.message || 'Đã dừng workflow')
      else message.success(result?.message || 'Đã chạy workflow')
    } catch (error: any) {
      notiError(error, 'Chạy workflow thất bại')
    } finally {
      setRunningWorkflowDeviceId('')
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
      notiError(error, 'Dừng workflow thất bại')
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
      <div className="device-header rounded-3xl p-5">
        <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <div className="flex items-center gap-3">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[linear-gradient(135deg,var(--theme-primary),var(--theme-accent))] text-white shadow-[0_0_24px_rgba(42,170,125,0.3)]">
                <AppstoreOutlined />
              </div>

              <div>
                <h2 className="m-0 text-xl font-bold text-[var(--text-primary)]">Random & Change Device</h2>
                <div className="mt-1 text-sm text-[var(--text-tertiary)]">Load thiết bị, random/change hoặc chạy workflow từng device.</div>
              </div>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Badge tone="success">Realtime</Badge>

            <GradientButton onClick={() => refetchDevices()}>
              <ReloadOutlined />
              <span className="ml-2">{loading ? 'Đang load...' : 'Load devices'}</span>
            </GradientButton>
          </div>
        </div>
      </div>

      <DeviceTable
        devices={devices}
        loading={loading}
        randomLoading={randomLoading}
        selectedDevice={selectedDevice}
        workflowLoading={isRunningWorkflow || runningWorkflowDeviceIds.length > 0}
        workflowStopping={isStoppingWorkflow}
        runningWorkflowDeviceIds={runningWorkflowDeviceIds}
        onOpenRandom={handleOpenRandom}
        onOpenWorkflow={handleOpenWorkflowModal}
        onOpenLogs={handleOpenLogs}
        onStopWorkflow={handleStopWorkflow}
      />

      <DeviceWorkflowLogDrawer open={!!logDeviceId} deviceId={logDeviceId} onClose={() => setLogDeviceId('')} />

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
                    Chạy workflow
                  </h3>
                  <div className="mt-1 truncate text-sm font-normal text-slate-500">
                    {getDeviceKey(workflowDevice) || 'Chưa chọn thiết bị'}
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
            <div className="text-xs leading-5 text-slate-500">Chọn workflow đã lưu để chạy trên thiết bị này.</div>

            <div className="flex justify-end gap-2">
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
                Chạy workflow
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
                  <div className="mt-1 text-xs text-[var(--text-tertiary)]">Workflow sẽ chạy tuần tự trên thiết bị đã chọn.</div>
                </div>
                <Badge tone="blue">1 thiết bị</Badge>
              </div>

              <div className="rounded-xl border border-[#AAD6FF] bg-blue-50/50 px-4 py-3">
                <div className="text-xs text-[var(--text-tertiary)]">Thiết bị</div>
                <div className="mt-1 font-semibold text-[var(--text-primary)]">{getDeviceKey(workflowDevice) || 'Không rõ'}</div>
              </div>

              <FloatingField
                name="workflowId"
                label="Workflow"
                type="select"
                required
                rules={[{ required: true, message: 'Vui lòng chọn workflow' }]}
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
