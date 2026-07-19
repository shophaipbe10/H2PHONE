import { CloseOutlined, PlayCircleOutlined } from '@ant-design/icons'
import { Form, Modal } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { notiError } from '@/utils/notiError'

type SelectOption = { label: string; value: string }

type WorkflowRunModalProps = {
  open: boolean
  workflowName?: string
  deviceOptions: SelectOption[]
  devicesLoading: boolean
  loading: boolean
  onClose: () => void
  onRun: (deviceId: string) => Promise<void>
}

export default function WorkflowRunModal({
  open,
  workflowName,
  deviceOptions,
  devicesLoading,
  loading,
  onClose,
  onRun,
}: WorkflowRunModalProps) {
  const [form] = Form.useForm<{ deviceId: string }>()

  const handleClose = () => {
    form.resetFields()
    onClose()
  }

  const handleRun = async () => {
    try {
      const values = await form.validateFields()
      await onRun(values.deviceId)
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form })
        return
      }

      notiError(error)
    }
  }

  return (
    <Modal
      rootClassName="workflow-test-run-modal"
      open={open}
      onCancel={handleClose}
      afterOpenChange={(nextOpen) => !nextOpen && form.resetFields()}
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
                <div className="mt-1 truncate text-sm font-normal text-slate-500">{workflowName || 'Workflow chưa lưu'}</div>
              </div>
            </div>
            <button
              type="button"
              onClick={handleClose}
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
          <div className="text-xs leading-5 text-slate-500">Chọn thiết bị từ danh sách API để chạy thử workflow.</div>
          <div className="flex justify-end gap-2">
            <GradientButton
              variant="neutral"
              onClick={handleClose}
              disabled={loading}
              className="border border-[#AAD6FF] hover:border-[#2350DB]"
            >
              Huỷ
            </GradientButton>
            <GradientButton variant="primary" icon={<PlayCircleOutlined />} loading={loading} onClick={handleRun}>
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
        <Form form={form} layout="vertical" className="workflow-test-run-form [&_.ant-form-item]:!mb-0 [&_.ant-select-single]:!h-10">
          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="flex items-center justify-between gap-3 border-b border-slate-100 pb-3">
              <div>
                <div className="font-bold text-[var(--text-primary)]">Thông tin chạy thử</div>
                <div className="mt-1 text-xs text-[var(--text-tertiary)]">Workflow sẽ chạy tuần tự trên một thiết bị.</div>
              </div>
              <Badge tone="blue">{deviceOptions.length} thiết bị</Badge>
            </div>
            <FloatingField
              name="deviceId"
              label="Device ID"
              type="select"
              required
              options={deviceOptions}
              style={STYLES.DEFAULT}
              config={{ loading: devicesLoading, allowClear: true, select: { showSearch: true } }}
            />
          </section>
        </Form>
      </div>
    </Modal>
  )
}
