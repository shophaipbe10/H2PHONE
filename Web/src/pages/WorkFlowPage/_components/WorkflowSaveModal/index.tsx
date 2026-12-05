import { CloseOutlined, SaveOutlined } from '@ant-design/icons'
import { Form, Modal } from 'antd'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { notiError } from '@/utils/notiError'

type WorkflowSaveModalProps = {
  open: boolean
  defaultValue?: string
  isUpdate: boolean
  loading: boolean
  onClose: () => void
  onSubmit: (name: string) => Promise<void>
}

export default function WorkflowSaveModal({ open, defaultValue, isUpdate, loading, onClose, onSubmit }: WorkflowSaveModalProps) {
  const [form] = Form.useForm<{ name: string }>()

  const handleClose = () => {
    form.resetFields()
    onClose()
  }

  const handleSubmit = async () => {
    try {
      const values = await form.validateFields()
      await onSubmit(values.name.trim())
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
      rootClassName="workflow-save-modal"
      open={open}
      onCancel={handleClose}
      afterOpenChange={(nextOpen) => nextOpen && form.setFieldsValue({ name: defaultValue || '' })}
      width={560}
      centered
      destroyOnClose
      closable={false}
      title={
        <div className="border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5 py-4">
          <div className="flex items-center justify-between gap-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-xl text-white shadow-lg shadow-blue-100">
                <SaveOutlined />
              </div>
              <div>
                <h3 className="m-0 text-lg font-bold text-[var(--text-primary)]">
                  {isUpdate ? 'Cập nhật luồng chạy' : 'Lưu luồng chạy mới'}
                </h3>
                <div className="mt-1 text-sm font-normal text-slate-500">Luồng mới sẽ nằm ở Chưa xếp; bạn có thể kéo vào thư mục sau khi lưu.</div>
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
        <div className="flex justify-end gap-2 border-t border-[#AAD6FF] bg-white px-5 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF]">
          <ActionButton
            variant="neutral"
            onClick={handleClose}
            disabled={loading}
            className="border border-[#AAD6FF] hover:border-[#2350DB]"
          >
            Huỷ
          </ActionButton>
          <ActionButton variant="primary" icon={<SaveOutlined />} loading={loading} onClick={handleSubmit}>
            {isUpdate ? 'Cập nhật' : 'Lưu luồng chạy'}
          </ActionButton>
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
        <Form form={form} layout="vertical" className="workflow-save-form [&_.ant-form-item]:!mb-0">
          <section className="rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <FloatingField
              name="name"
              label="Tên luồng chạy"
              required
              rules={[{ required: true, whitespace: true, message: 'Vui lòng nhập tên luồng chạy' }]}
              style={STYLES.DEFAULT}
            />
          </section>
        </Form>
      </div>
    </Modal>
  )
}
