import { CloseOutlined, DeleteOutlined, ReloadOutlined } from '@ant-design/icons'
import { Modal } from 'antd'
import type { ReactNode } from 'react'
import ActionButton from '@/components/ActionButton'

type DeleteConfirmModalProps = {
  open: boolean
  title?: string
  description: ReactNode
  confirmText?: string
  loading?: boolean
  onCancel: () => void
  onConfirm: () => void | Promise<void>
  action?: 'delete' | 'reboot'
}

export default function DeleteConfirmModal({
  open,
  title = 'Xác nhận xoá?',
  description,
  confirmText = 'Xoá',
  loading = false,
  onCancel,
  onConfirm,
  action = 'delete',
}: DeleteConfirmModalProps) {
  const isReboot = action === 'reboot'
  return (
    <Modal
      rootClassName="delete-confirm-modal"
      open={open}
      onCancel={onCancel}
      width={520}
      centered
      destroyOnClose
      closable={false}
      maskClosable={!loading}
      keyboard={!loading}
      title={
        <div className={`border-b border-[#AAD6FF] px-5 py-4 ${isReboot ? 'bg-gradient-to-r from-amber-50 to-blue-50' : 'bg-gradient-to-r from-red-50 via-orange-50 to-blue-50'}`}>
          <div className="flex items-center justify-between gap-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className={`flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl text-xl text-white shadow-lg ${isReboot ? 'bg-gradient-to-br from-amber-600 to-amber-500 shadow-amber-100' : 'bg-gradient-to-br from-red-600 to-red-500 shadow-red-100'}`}>
                {isReboot ? <ReloadOutlined /> : <DeleteOutlined />}
              </div>
              <h3 className="m-0 min-w-0 text-lg font-bold text-[var(--text-primary)]">{title}</h3>
            </div>
            <button
              type="button"
              onClick={onCancel}
              disabled={loading}
              aria-label="Đóng modal xác nhận xoá"
              className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#FEE4E2] text-[#D92D20] transition hover:bg-[#FECDCA] disabled:cursor-not-allowed disabled:opacity-50"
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
            disabled={loading}
            className="w-full border border-[#AAD6FF] hover:border-[#2350DB] sm:w-auto"
          >
            Huỷ
          </ActionButton>
          <ActionButton
            variant={isReboot ? 'warning' : 'danger'}
            icon={isReboot ? <ReloadOutlined /> : <DeleteOutlined />}
            loading={loading}
            disabled={loading}
            onClick={onConfirm}
            className="w-full sm:w-auto"
          >
            {confirmText}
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
        <section className="rounded-2xl border border-[#AAD6FF] bg-white p-4 text-sm leading-6 text-[var(--text-secondary)] shadow-[0px_4px_4px_0px_#ACC9FF99]">
          {description}
        </section>
      </div>
    </Modal>
  )
}
