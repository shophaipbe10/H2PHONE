import { useState, type Ref } from 'react'
import { DragDropProvider, useDraggable, useDroppable } from '@dnd-kit/react'
import { Dropdown, message, Modal, Skeleton } from 'antd'
import { CloseOutlined, DeleteOutlined, EditOutlined, FolderOutlined, HolderOutlined, MoreOutlined, PlusOutlined, RightOutlined } from '@ant-design/icons'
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
  loading?: boolean
  selectedWorkflowId?: string
  onOpenWorkflow: (id: string) => void
  onClose?: () => void
}

type DragItem = { kind: 'folder' | 'workflow'; id: string }

function FolderDropRow({ id, children }: { id: string; children: (handleRef: Ref<HTMLButtonElement>) => React.ReactNode }) {
  const { ref: dragRef, handleRef, isDragging } = useDraggable({ id: `folder:${id}`, data: { kind: 'folder', id } satisfies DragItem })
  const { ref: dropRef, isDropTarget } = useDroppable({ id: `folder:${id}`, data: { kind: 'folder', id } satisfies DragItem })
  return <div ref={(element) => { dragRef(element); dropRef(element) }} className={`flex items-center overflow-hidden rounded-lg border transition-colors ${isDragging ? 'opacity-60' : ''} ${isDropTarget ? 'border-blue-500 bg-blue-100 ring-1 ring-inset ring-blue-500' : 'border-transparent hover:border-blue-100 hover:bg-blue-50'}`}>{children(handleRef as Ref<HTMLButtonElement>)}</div>
}

function WorkflowDropRow({ id, selected, children }: { id: string; selected: boolean; children: (handleRef: Ref<HTMLButtonElement>) => React.ReactNode }) {
  const { ref: dragRef, handleRef, isDragging } = useDraggable({ id: `workflow:${id}`, data: { kind: 'workflow', id } satisfies DragItem })
  const { ref: dropRef, isDropTarget } = useDroppable({ id: `workflow:${id}`, data: { kind: 'workflow', id } satisfies DragItem, accept: (source) => source.data?.kind === 'workflow' })
  return <div ref={(element) => { dragRef(element); dropRef(element) }} className={`group ml-5 flex items-center rounded-lg border px-2 py-1.5 text-sm transition-colors ${isDragging ? 'opacity-60' : ''} ${isDropTarget ? 'border-blue-500 bg-blue-100 ring-2 ring-inset ring-blue-500' : selected ? 'border-blue-400 bg-blue-50 font-semibold text-blue-800 shadow-sm' : 'border-transparent hover:border-blue-100 hover:bg-slate-50'}`}>{children(handleRef as Ref<HTMLButtonElement>)}</div>
}

export default function WorkflowFolderManager({ folders, workflows, loading = false, selectedWorkflowId, onOpenWorkflow, onClose }: Props) {
  const [expandedFolders, setExpandedFolders] = useState<Set<string>>(() => new Set(['']))
  const [createOpen, setCreateOpen] = useState(false)
  const [newFolderName, setNewFolderName] = useState('')
  const [editingFolderId, setEditingFolderId] = useState<string | null>(null)
  const [renameValue, setRenameValue] = useState('')
  const [createFolder, { isLoading: creating }] = useCreateWorkflowFolderMutation()
  const [renameFolder, { isLoading: renaming }] = useRenameWorkflowFolderMutation()
  const [deleteFolder] = useDeleteWorkflowFolderMutation()
  const [moveWorkflow] = useMoveWorkflowToFolderMutation()
  const [reorderFolders] = useReorderWorkflowFoldersMutation()
  const [reorderWorkflows] = useReorderWorkflowsMutation()
  const { confirmDelete } = useDeleteConfirmAction()
  const allFolders = folders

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
    if (sourceId === targetId) return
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
          {loading ? <Skeleton.Button active size="small" shape="circle" style={{ width: 24, height: 24 }} /> :
            <span className="rounded-full bg-blue-100 px-2 py-0.5 text-xs font-semibold text-blue-700">{workflows.length}</span>}
          <button type="button" aria-label="Tạo thư mục" title="Tạo thư mục" onClick={() => setCreateOpen(true)} className="flex h-8 w-8 items-center justify-center rounded-lg border border-blue-200 bg-white text-blue-600 transition-colors hover:border-blue-500 hover:bg-blue-50">
            <PlusOutlined />
          </button>
        </div>
      </div>

      <DragDropProvider onDragEnd={(event) => {
        if (event.canceled) return
        const source = event.operation.source?.data as DragItem | undefined
        const target = event.operation.target?.data as DragItem | undefined
        if (!source || !target) return
        const element = event.operation.target?.element
        const after = element && event.nativeEvent instanceof PointerEvent
          ? event.nativeEvent.clientY > element.getBoundingClientRect().top + element.getBoundingClientRect().height / 2
          : false
        if (source.kind === 'folder' && target.kind === 'folder') void handleReorderFolder(source.id, target.id, after)
        if (source.kind === 'workflow' && target.kind === 'folder') void handleMove(source.id, target.id)
        if (source.kind === 'workflow' && target.kind === 'workflow') {
          const workflow = workflows.find((item) => item.id === target.id)
          if (workflow) void handleReorderWorkflow(source.id, target.id, workflow.folderId || '', after)
        }
      }}>
      <div className="min-h-0 flex-1 overflow-y-auto p-2.5">
        {loading ? <div className="space-y-3 p-1" role="status" aria-label="Đang tải thư mục luồng chạy">
          {[70, 100, 82, 96, 74, 88, 110].map((width, index) => (
            <div key={index} className="flex h-10 items-center gap-3 rounded-lg px-2">
              <Skeleton.Button active size="small" shape="square" style={{ width: 16, height: 16 }} />
              <Skeleton.Input active size="small" style={{ width }} />
              <div className="ml-auto"><Skeleton.Button active size="small" shape="circle" style={{ width: 22, height: 22 }} /></div>
            </div>
          ))}
        </div> : allFolders.map((folder) => {
          const folderWorkflows = workflows
            .filter((workflow) => (workflow.folderId || '') === folder.id)
            .sort((first, second) => (first.sortOrder ?? 0) - (second.sortOrder ?? 0) || (second.updatedAt || '').localeCompare(first.updatedAt || ''))
          const isExpanded = expandedFolders.has(folder.id)
          return (
            <div key={folder.id || 'unfiled'} className="mb-1.5">
              <FolderDropRow id={folder.id}>{(handleRef) => <>
                <button ref={handleRef} type="button" aria-label={`Kéo sắp xếp thư mục ${folder.name}`} title="Kéo sắp xếp thư mục" className="flex h-9 w-7 shrink-0 touch-none cursor-grab items-center justify-center text-slate-400 hover:text-blue-600 active:cursor-grabbing"><HolderOutlined /></button>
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
                      { key: 'delete', label: 'Xóa thư mục', icon: <DeleteOutlined />, onClick: () => handleDelete(folder) },
                    ] }}
                  >
                    <button type="button" aria-label={`Tùy chọn thư mục ${folder.name}`} className="px-2 py-2 text-[var(--text-tertiary)] hover:text-blue-600"><MoreOutlined /></button>
                  </Dropdown>
                )}
              </>}</FolderDropRow>

              {isExpanded && folderWorkflows.map((workflow) => (
                <WorkflowDropRow key={workflow.id} id={workflow.id} selected={selectedWorkflowId === workflow.id}>{(handleRef) => <>
                  <button ref={handleRef} type="button" aria-label={`Kéo sắp xếp luồng ${workflow.name}`} title="Kéo sắp xếp luồng" className="mr-1 flex h-7 w-5 shrink-0 touch-none cursor-grab items-center justify-center text-slate-400 hover:text-blue-600 active:cursor-grabbing"><HolderOutlined /></button>
                  <button type="button" className={`min-w-0 flex-1 truncate text-left ${selectedWorkflowId === workflow.id ? 'text-blue-800' : 'text-[var(--text-primary)]'}`} title={workflow.name} onClick={() => { onOpenWorkflow(workflow.id); onClose?.() }}>
                    {workflow.name}
                  </button>
                </>}</WorkflowDropRow>
              ))}
            </div>
          )
        })}
      </div>
      </DragDropProvider>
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
