import { CloseOutlined, ExclamationCircleOutlined, PoweroffOutlined } from '@ant-design/icons'
import { Modal } from 'antd'
import ActionButton from '@/components/ActionButton'

type AppCloseConfirmModalProps = {
  open: boolean
  runningWorkflowCount: number
  onCancel: () => void
  onConfirm: () => void
}

export default function AppCloseConfirmModal({
  open,
  runningWorkflowCount,
  onCancel,
  onConfirm,
}: AppCloseConfirmModalProps) {
  return (
    <Modal
      rootClassName="app-close-confirm-modal"
      open={open}
      onCancel={onCancel}
      width={520}
      centered
      destroyOnClose
      closable={false}
      title={
        <div className="border-b border-[#AAD6FF] bg-gradient-to-r from-red-50 via-orange-50 to-blue-50 px-5 py-4">
          <div className="flex items-center justify-between gap-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-orange-500 to-red-500 text-xl text-white shadow-lg shadow-orange-100">
                <ExclamationCircleOutlined />
              </div>
              <h3 className="m-0 min-w-0 text-lg font-bold text-[var(--text-primary)]">
                Xác nhận tắt H2PHONE
              </h3>
            </div>
            <button
              type="button"
              onClick={onCancel}
              aria-label="Đóng modal xác nhận tắt ứng dụng"
              className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#FEE4E2] text-[#D92D20] transition hover:bg-[#FECDCA]"
            >
              <CloseOutlined className="text-sm" />
            </button>
          </div>
        </div>
      }
      footer={
        <div className="flex flex-col-reverse gap-3 border-t border-[#AAD6FF] bg-white px-5 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF] sm:flex-row sm:justify-end">
          <ActionButton
            variant="neutral"
            onClick={onCancel}
            className="w-full border border-[#AAD6FF] hover:border-[#2350DB] sm:w-auto"
          >
            Huỷ
          </ActionButton>
          <ActionButton
            variant="danger"
            icon={<PoweroffOutlined />}
            onClick={onConfirm}
            className="w-full sm:w-auto"
          >
            Tắt ứng dụng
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
        <section className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 text-sm leading-6 text-[var(--text-secondary)] shadow-[0px_4px_4px_0px_#ACC9FF99]">
          {runningWorkflowCount < 0 ? (
            <p className="m-0">Không kiểm tra được số workflow đang chạy.</p>
          ) : (
            <p className="m-0">
              Đang có <strong className="text-red-600">{runningWorkflowCount} thiết bị</strong> chạy workflow.
            </p>
          )}
          <p className="m-0">Tắt H2PHONE sẽ dừng toàn bộ workflow đang chạy. Bạn vẫn muốn tắt?</p>
        </section>
      </div>
    </Modal>
  )
}
