import { useState, type DragEvent } from 'react'
import { Dropdown, message, Modal } from 'antd'
import { CloseOutlined, DeleteOutlined, EditOutlined, FolderOutlined, MoreOutlined, PlusOutlined, RightOutlined } from '@ant-design/icons'
import ActionButton from '@/components/ActionButton'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import { notiError } from '@/utils/notiError'
import type { WorkflowFileItem, WorkflowFolderItem } from '@/types/workFlow.type'
import {
  useCreateWorkflowFolderMutation,
  useDeleteWorkflowFolderMutation,
  useMoveWorkflowToFolderMutation,
  useReorderWorkflowFoldersMutation,
  useReorderWorkflowsMutation,
  useRenameWorkflowFolderMutation,
} from '@/services/workFlow.service'

type Props = {
  folders: WorkflowFolderItem[]
  workflows: WorkflowFileItem[]
  selectedWorkflowId?: string
  onOpenWorkflow: (id: string) => void
  onClose?: () => void
}

const setWorkflowDragPreview = (event: DragEvent<HTMLElement>, name: string) => {
  const preview = document.createElement('div')
  preview.textContent = name
  preview.style.cssText = 'position:fixed;top:0;left:0;z-index:9999;max-width:220px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;padding:7px 12px;border:1px solid #60a5fa;border-radius:8px;background:#eff6ff;color:#1e40af;font:600 14px sans-serif;pointer-events:none;box-shadow:none;'
  document.body.appendChild(preview)
  event.dataTransfer.setDragImage(preview, 12, 16)
  window.setTimeout(() => preview.remove(), 0)
}

export default function WorkflowFolderManager({ folders, workflows, selectedWorkflowId, onOpenWorkflow, onClose }: Props) {
  const [expandedFolders, setExpandedFolders] = useState<Set<string>>(() => new Set(['']))
  const [createOpen, setCreateOpen] = useState(false)
  const [newFolderName, setNewFolderName] = useState('')
  const [editingFolderId, setEditingFolderId] = useState<string | null>(null)
  const [renameValue, setRenameValue] = useState('')
  const [dropTargetId, setDropTargetId] = useState<string | null>(null)
  const [dropWorkflowId, setDropWorkflowId] = useState<string | null>(null)
  const [dropAfter, setDropAfter] = useState(false)
  const [createFolder, { isLoading: creating }] = useCreateWorkflowFolderMutation()
  const [renameFolder, { isLoading: renaming }] = useRenameWorkflowFolderMutation()
  const [deleteFolder] = useDeleteWorkflowFolderMutation()
  const [moveWorkflow] = useMoveWorkflowToFolderMutation()
  const [reorderFolders] = useReorderWorkflowFoldersMutation()
  const [reorderWorkflows] = useReorderWorkflowsMutation()
  const { confirmDelete } = useDeleteConfirmAction()
  const allFolders = [{ id: '', name: 'Chưa xếp', sortOrder: -1 }, ...folders]

  const toggleFolder = (folderId: string) => {
    setExpandedFolders((current) => {
      const next = new Set(current)
      if (next.has(folderId)) next.delete(folderId)
      else next.add(folderId)
      return next
    })
  }

  const handleCreate = async () => {
    const name = newFolderName.trim()
    if (!name) { message.warning('Nhập tên thư mục'); return }
    try {
      const folder = await createFolder(name).unwrap()
      setNewFolderName('')
      setCreateOpen(false)
      setExpandedFolders((current) => new Set([...current, folder.id]))
      message.success('Đã tạo thư mục')
    } catch (error) { notiError(error, 'Không tạo được thư mục') }
  }

  const handleRename = async () => {
    if (!editingFolderId || !renameValue.trim()) return
    try {
      await renameFolder({ id: editingFolderId, name: renameValue.trim() }).unwrap()
      setEditingFolderId(null)
      setRenameValue('')
      message.success('Đã đổi tên thư mục')
    } catch (error) { notiError(error, 'Không đổi được tên thư mục') }
  }

  const handleDelete = (folder: WorkflowFolderItem) => {
    confirmDelete({
      title: `Xóa thư mục “${folder.name}”?`,
      description: 'Các luồng trong thư mục này sẽ chuyển về Chưa xếp.',
      confirmText: 'Xóa thư mục',
      onConfirm: async () => {
        try {
          await deleteFolder(folder.id).unwrap()
          message.success('Đã xóa thư mục')
        } catch (error) {
          notiError(error, 'Không xóa được thư mục')
          return false
        }
      },
    })
  }

  const handleMove = async (workflowId: string, folderId: string) => {
    const workflow = workflows.find((item) => item.id === workflowId)
    if (!workflow || (workflow.folderId || '') === folderId) return
    try {
      await moveWorkflow({ id: workflowId, folderId }).unwrap()
      setExpandedFolders((current) => new Set([...current, folderId]))
    } catch (error) { notiError(error, 'Không chuyển được luồng') }
  }

  const handleReorderFolder = async (sourceId: string, targetId: string, after: boolean) => {
    if (!sourceId || sourceId === targetId) return
    const ids = folders.map((folder) => folder.id).filter((id) => id !== sourceId)
    const targetIndex = ids.indexOf(targetId)
    if (targetIndex < 0) return
    ids.splice(targetIndex + (after ? 1 : 0), 0, sourceId)
    try { await reorderFolders(ids).unwrap() }
    catch (error) { notiError(error, 'Không sắp xếp được thư mục') }
  }

  const handleReorderWorkflow = async (sourceId: string, targetId: string, folderId: string, after: boolean) => {
    if (sourceId === targetId) return
    const source = workflows.find((item) => item.id === sourceId)
    if (!source) return
    const ids = workflows
      .filter((item) => (item.folderId || '') === folderId && item.id !== sourceId)
      .sort((first, second) => (first.sortOrder ?? 0) - (second.sortOrder ?? 0) || (second.updatedAt || '').localeCompare(first.updatedAt || ''))
      .map((item) => item.id)
    const targetIndex = ids.indexOf(targetId)
    if (targetIndex < 0) return
    ids.splice(targetIndex + (after ? 1 : 0), 0, sourceId)
    try {
      if ((source.folderId || '') !== folderId) await moveWorkflow({ id: sourceId, folderId }).unwrap()
      await reorderWorkflows({ folderId, workflowIds: ids }).unwrap()
      setExpandedFolders((current) => new Set([...current, folderId]))
    } catch (error) { notiError(error, 'Không sắp xếp được luồng') }
  }

  return (
    <div className="flex h-full w-full flex-col bg-white">
      <div className="flex h-[76px] shrink-0 items-center justify-between gap-2 border-b border-[var(--border-default)] bg-slate-50/70 px-4">
        <div className="min-w-0 text-sm font-bold text-[var(--text-primary)]">Thư mục luồng chạy</div>
        <div className="flex shrink-0 items-center gap-2">
          <span className="rounded-full bg-blue-100 px-2 py-0.5 text-xs font-semibold text-blue-700">{workflows.length}</span>
          <button type="button" aria-label="Tạo thư mục" title="Tạo thư mục" onClick={() => setCreateOpen(true)} className="flex h-8 w-8 items-center justify-center rounded-lg border border-blue-200 bg-white text-blue-600 transition-colors hover:border-blue-500 hover:bg-blue-50">
            <PlusOutlined />
          </button>
        </div>
      </div>

      <div className="min-h-0 flex-1 overflow-y-auto p-2.5">
        {allFolders.map((folder) => {
          const folderWorkflows = workflows
            .filter((workflow) => (workflow.folderId || '') === folder.id)
            .sort((first, second) => (first.sortOrder ?? 0) - (second.sortOrder ?? 0) || (second.updatedAt || '').localeCompare(first.updatedAt || ''))
          const isExpanded = expandedFolders.has(folder.id)
          return (
            <div key={folder.id || 'unfiled'} className="mb-1.5">
              <div
                draggable={folder.id !== ''}
                onDragStart={(event) => {
                  if (!folder.id) return
                  event.dataTransfer.effectAllowed = 'move'
                  event.dataTransfer.setData('application/x-h2phone-folder', folder.id)
                }}
                onDragOver={(event) => {
                  if (event.dataTransfer.types.includes('application/x-h2phone-folder') && !folder.id) return
                  event.preventDefault()
                  setDropTargetId(folder.id)
                  setDropAfter(event.clientY > event.currentTarget.getBoundingClientRect().top + event.currentTarget.clientHeight / 2)
                }}
                onDragLeave={() => setDropTargetId(null)}
                onDrop={(event) => {
                  event.preventDefault()
                  setDropTargetId(null)
                  const workflowId = event.dataTransfer.getData('application/x-h2phone-workflow')
                  if (workflowId) void handleMove(workflowId, folder.id)
                  const sourceFolderId = event.dataTransfer.getData('application/x-h2phone-folder')
                  if (sourceFolderId) void handleReorderFolder(sourceFolderId, folder.id, event.clientY > event.currentTarget.getBoundingClientRect().top + event.currentTarget.clientHeight / 2)
                }}
                className={`flex items-center overflow-hidden rounded-lg border transition-colors ${dropTargetId === folder.id ? 'border-blue-500 bg-blue-100 ring-1 ring-inset ring-blue-500' : 'border-transparent hover:border-blue-100 hover:bg-blue-50'}`}
              >
                <button
                  type="button"
                  onClick={() => toggleFolder(folder.id)}
                  className="flex min-w-0 flex-1 items-center gap-2 px-2 py-2.5 text-left text-sm font-semibold text-[var(--text-primary)]"
                >
                  <RightOutlined className={`text-[10px] transition-transform ${isExpanded ? 'rotate-90' : ''}`} />
                  <FolderOutlined className="text-blue-600" />
                  <span className="min-w-0 flex-1 truncate">{folder.name}</span>
                  <span className="min-w-5 rounded-full bg-slate-100 px-1.5 py-0.5 text-center tabular-nums text-[11px] font-semibold text-slate-500">{folderWorkflows.length}</span>
                </button>
                {folder.id && (
                  <Dropdown
                    trigger={['click']}
                    menu={{ items: [
                      { key: 'rename', label: 'Đổi tên', onClick: () => { setEditingFolderId(folder.id); setRenameValue(folder.name) } },
                      ...(folder.id === 'main' ? [] : [{ key: 'delete', label: 'Xóa thư mục', icon: <DeleteOutlined />, onClick: () => handleDelete(folder) }]),
                    ] }}
                  >
                    <button type="button" aria-label={`Tùy chọn thư mục ${folder.name}`} className="px-2 py-2 text-[var(--text-tertiary)] hover:text-blue-600"><MoreOutlined /></button>
                  </Dropdown>
                )}
              </div>

              {isExpanded && folderWorkflows.map((workflow) => (
                <div
                  key={workflow.id}
                  draggable
                  onDragStart={(event) => {
                    event.stopPropagation()
                    setWorkflowDragPreview(event, workflow.name)
                    event.dataTransfer.effectAllowed = 'move'
                    event.dataTransfer.setData('application/x-h2phone-workflow', workflow.id)
                  }}
                  onDragOver={(event) => {
                    if (!event.dataTransfer.types.includes('application/x-h2phone-workflow')) return
                    event.preventDefault()
                    event.stopPropagation()
                    setDropWorkflowId(workflow.id)
                    setDropAfter(event.clientY > event.currentTarget.getBoundingClientRect().top + event.currentTarget.clientHeight / 2)
                  }}
                  onDragLeave={() => setDropWorkflowId(null)}
                  onDrop={(event) => {
                    event.preventDefault()
                    event.stopPropagation()
                    setDropWorkflowId(null)
                    const sourceId = event.dataTransfer.getData('application/x-h2phone-workflow')
                    if (sourceId) void handleReorderWorkflow(sourceId, workflow.id, folder.id, event.clientY > event.currentTarget.getBoundingClientRect().top + event.currentTarget.clientHeight / 2)
                  }}
                  className={`group ml-5 flex items-center rounded-lg border px-2 py-1.5 text-sm transition-colors ${dropWorkflowId === workflow.id ? `border-blue-500 bg-blue-100 ${dropAfter ? 'border-b-2' : 'border-t-2'}` : selectedWorkflowId === workflow.id ? 'border-blue-400 bg-blue-50 font-semibold text-blue-800 shadow-sm' : 'border-transparent hover:border-blue-100 hover:bg-slate-50'}`}
                >
                  <button type="button" className={`min-w-0 flex-1 truncate text-left ${selectedWorkflowId === workflow.id ? 'text-blue-800' : 'text-[var(--text-primary)]'}`} title={workflow.name} onClick={() => { onOpenWorkflow(workflow.id); onClose?.() }}>
                    {workflow.name}
                  </button>
                </div>
              ))}
            </div>
          )
        })}
      </div>
      <Modal
        rootClassName="workflow-folder-editor-modal"
        open={createOpen || editingFolderId !== null}
        onCancel={() => { setCreateOpen(false); setEditingFolderId(null) }}
        centered
        width={480}
        closable={false}
        title={
          <div className="flex items-center justify-between gap-3 border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5 py-4">
            <div className="flex min-w-0 items-center gap-3">
              <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-blue-600 text-lg text-white">{createOpen ? <PlusOutlined /> : <EditOutlined />}</div>
              <div className="min-w-0">
                <div className="text-base font-bold text-[var(--text-primary)]">{createOpen ? 'Tạo thư mục' : 'Đổi tên thư mục'}</div>
                {!createOpen && <div className="truncate text-sm font-normal text-slate-500">{folders.find((folder) => folder.id === editingFolderId)?.name}</div>}
              </div>
            </div>
            <button type="button" aria-label="Đóng" onClick={() => { setCreateOpen(false); setEditingFolderId(null) }} className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-red-50 text-red-600 hover:bg-red-100"><CloseOutlined /></button>
          </div>
        }
        footer={
          <div className="flex justify-end gap-2 border-t border-[#AAD6FF] bg-white px-5 py-4">
            <ActionButton variant="neutral" onClick={() => { setCreateOpen(false); setEditingFolderId(null) }}>Hủy</ActionButton>
            <ActionButton variant="primary" icon={createOpen ? <PlusOutlined /> : <EditOutlined />} loading={createOpen ? creating : renaming} disabled={!(createOpen ? newFolderName : renameValue).trim()} onClick={() => void (createOpen ? handleCreate() : handleRename())}>{createOpen ? 'Tạo thư mục' : 'Đổi tên'}</ActionButton>
          </div>
        }
        styles={{ header: { padding: 0, marginBottom: 0 }, content: { padding: 0, overflow: 'hidden', borderRadius: 20 }, body: { padding: 0 }, footer: { padding: 0, marginTop: 0 } }}
      >
        <div className="bg-slate-50 p-5">
          <section className="rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <FloatingField label="Tên thư mục" value={createOpen ? newFolderName : renameValue} onChange={createOpen ? setNewFolderName : setRenameValue} style={STYLES.DEFAULT} />
          </section>
        </div>
      </Modal>
    </div>
  )
}
