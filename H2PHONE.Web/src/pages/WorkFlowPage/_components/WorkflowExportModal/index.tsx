import { CloseOutlined, DownloadOutlined } from '@ant-design/icons'
import { Form, Modal } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { notiError } from '@/utils/notiError'

type WorkflowExportModalProps = {
  open: boolean
  workflowOptions: Array<{ label: string; value: string }>
  defaultWorkflowIds?: string[]
  onClose: () => void
  onExport: (workflowIds: string[]) => void
}

type WorkflowExportFormValues = {
  workflowIds: string[]
}

export default function WorkflowExportModal({
  open,
  workflowOptions,
  defaultWorkflowIds = [],
  onClose,
  onExport,
}: WorkflowExportModalProps) {
  const [form] = Form.useForm<WorkflowExportFormValues>()

  const handleClose = () => {
    form.resetFields()
    onClose()
  }

  const handleExport = async () => {
    try {
      const values = await form.validateFields()
      onExport(values.workflowIds)
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form })
        return
      }

      notiError(error, 'Không thể xuất luồng chạy')
    }
  }

  return (
    <Modal
      rootClassName="workflow-export-modal"
      open={open}
      onCancel={handleClose}
      afterOpenChange={(nextOpen) => {
        if (nextOpen) {
          form.setFieldsValue({ workflowIds: defaultWorkflowIds })
          return
        }

        form.resetFields()
      }}
      width={560}
      centered
      destroyOnClose
      closable={false}
      title={
        <div className="border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5 py-4">
          <div className="flex items-center justify-between gap-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-xl text-white shadow-lg shadow-blue-100">
                <DownloadOutlined />
              </div>
              <div className="min-w-0">
                <h3 className="m-0 text-lg font-bold text-[var(--text-primary)]">Xuất luồng chạy</h3>
                <div className="mt-1 text-sm font-normal text-slate-500">Chọn một hoặc nhiều luồng để xuất ra JSON.</div>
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
          <div className="text-xs leading-5 text-slate-500">Xuất nhiều luồng</div>
          <div className="flex justify-end gap-2">
            <GradientButton variant="neutral" onClick={handleClose} className="border border-[#AAD6FF] hover:border-[#2350DB]">
              Huỷ
            </GradientButton>
            <GradientButton variant="primary" icon={<DownloadOutlined />} onClick={handleExport}>
              Xuất JSON
            </GradientButton>
          </div>
        </div>
      }
      styles={{
        header: { padding: 0, marginBottom: 0, borderBottom: 'none', background: 'transparent' },
        content: { padding: 0, overflow: 'hidden', borderRadius: 20, background: '#fff' },
        body: { padding: 0 },
        footer: { padding: 0, marginTop: 0, borderTop: 'none' },
      }}
    >
      <div className="bg-slate-50 px-5 py-5">
        <Form form={form} layout="vertical" className="workflow-export-form [&_.ant-form-item]:!mb-0">
          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="flex items-center justify-between gap-3 border-b border-slate-100 pb-3">
              <div>
                <div className="font-bold text-[var(--text-primary)]">Danh sách luồng chạy</div>
                <div className="mt-1 text-xs text-[var(--text-tertiary)]">Có thể chọn nhiều hoặc chọn tất cả.</div>
              </div>
              <Badge tone="blue">{workflowOptions.length} luồng</Badge>
            </div>

            <FloatingField
              name="workflowIds"
              label="Luồng chạy"
              type="select"
              options={workflowOptions}
              required
              style={STYLES.DEFAULT}
              config={{ select: { mode: 'multiple', withAllOption: true, maxTagCount: 'responsive', showSearch: true } }}
            />
          </section>
        </Form>
      </div>
    </Modal>
  )
}
