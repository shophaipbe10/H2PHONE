import { CloseOutlined, PlayCircleOutlined } from '@ant-design/icons'
import { Form, Modal, type FormInstance } from 'antd'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import { useEffect, type RefObject } from 'react'
import dayjs from 'dayjs'

type WorkflowOption = {
  label: string
  value: string
}

type Props = {
  open: boolean
  form: FormInstance
  deviceIds: string[]
  workflowId?: string
  workflowOptions: WorkflowOption[]
  isAutoLoginWorkflow?: boolean
  scrollBodyRef?: RefObject<HTMLDivElement | null>
  loading?: boolean
  running?: boolean
  onWorkflowChange: (workflowId?: string) => void
  onRun: () => void
  onClose: () => void
}

export default function WorkflowRunModal({
  open,
  form,
  deviceIds,
  workflowId,
  workflowOptions,
  isAutoLoginWorkflow,
  scrollBodyRef,
  loading = false,
  running = false,
  onWorkflowChange,
  onRun,
  onClose,
}: Props) {
  useEffect(() => {
    if (!open || !isAutoLoginWorkflow) return
    if (form.getFieldValue('loginDate') == null)
      form.setFieldValue('loginDate', dayjs().subtract(1, 'day'))
    if (form.getFieldValue('loginPercent') == null)
      form.setFieldValue('loginPercent', 50)
  }, [form, open, isAutoLoginWorkflow])
  return (
    <Modal
      rootClassName="workflow-run-modal"
      open={open}
      onCancel={onClose}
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
                <h3 className="m-0 truncate bg-gradient-to-r from-blue-700 to-sky-500 bg-clip-text text-lg font-bold text-transparent">Chạy luồng</h3>
                <div className="mt-1 truncate text-sm font-normal text-slate-500">
                  {deviceIds.length ? `${deviceIds.length} thiết bị` : 'Chưa chọn thiết bị'}
                </div>
              </div>
            </div>
            <button
              type="button"
              onClick={onClose}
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
            <ActionButton variant="neutral" onClick={onClose} className="border border-[#AAD6FF] hover:border-[#2350DB]">Huỷ</ActionButton>
            <ActionButton
              variant="primary"
              icon={<PlayCircleOutlined />}
              loading={running}
              disabled={!workflowId || loading || running}
              onClick={onRun}
            >
              Chạy luồng
            </ActionButton>
          </div>
        </div>
      }
      styles={{
        header: { padding: 0, marginBottom: 0, borderBottom: 'none', background: 'transparent' },
        content: { padding: 0, overflow: 'hidden', borderRadius: 20, background: 'linear-gradient(169.83deg, #ffffff 0.21%, #e3f3ff 36.32%, #ffffff 80.97%)' },
        body: { padding: 0, background: 'transparent' },
        footer: { padding: 0, marginTop: 0, borderTop: 'none', background: 'transparent' },
      }}
    >
      <div ref={scrollBodyRef} className="max-h-[calc(100dvh-190px)] overflow-y-auto bg-slate-50 px-5 py-5">
        <Form form={form} layout="vertical" className="workflow-run-form [&_.ant-form-item]:!mb-0 [&_.ant-select-single]:!h-10">
          <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="flex items-center justify-between gap-3 border-b border-slate-100 pb-3">
              <div>
                <div className="font-bold text-[var(--text-primary)]">Thông tin chạy</div>
                <div className="mt-1 text-xs text-[var(--text-tertiary)]">Luồng sẽ chạy tuần tự trên thiết bị đã chọn.</div>
              </div>
              <Badge tone="blue">{deviceIds.length} thiết bị</Badge>
            </div>
            <div className="rounded-xl border border-[#AAD6FF] bg-blue-50/50 px-4 py-3">
              <div className="text-xs text-[var(--text-tertiary)]">Thiết bị</div>
              <div className="mt-1 break-words font-semibold text-[var(--text-primary)]">{deviceIds.join(', ') || 'Không rõ'}</div>
            </div>
            <FloatingField
              name="workflowId"
              label="Luồng chạy"
              type="select"
              required
              rules={[{ required: true, message: 'Vui lòng chọn luồng chạy' }]}
              value={workflowId}
              options={workflowOptions}
              onChange={(nextValue) => onWorkflowChange(nextValue as string | undefined)}
              style={STYLES.DEFAULT}
              config={{ loading, allowClear: true, select: { showSearch: true } }}
            />
            {isAutoLoginWorkflow && <>
              <FloatingField name="loginDate" label="Chọn ngày" type="date" required style={STYLES.DEFAULT} />
              <FloatingField name="loginPercent" label="Tỷ lệ login (%)" type="number" required rules={[{ required: true }, { type: 'number', min: 1, max: 100, message: 'Nhập tỷ lệ từ 1 đến 100%' }]} style={STYLES.DEFAULT} />
            </>}
          </section>
        </Form>
      </div>
    </Modal>
  )
}
