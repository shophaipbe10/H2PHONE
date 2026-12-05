import ActionButton from '@/components/ActionButton'
import {
  ApartmentOutlined,
  AppstoreAddOutlined,
  CopyOutlined,
  DeleteOutlined,
  DownloadOutlined,
  FileAddOutlined,
  FolderOutlined,
  PlayCircleOutlined,
  SaveOutlined,
  UploadOutlined,
} from '@ant-design/icons'
import { Dropdown, type MenuProps } from 'antd'

export type ArrangeColumnCount = 1 | 2 | 3 | 4

type Props = {
  onRun: () => void
  onSave: () => void
  onCopy: () => void
  onExport: () => void
  onImport: () => void
  onArrange: (columnCount: ArrangeColumnCount) => void
  onOpenNodePalette: () => void
  onOpenWorkflowFolders: () => void
  onNewWorkflow: () => void
  onDeleteWorkflow: () => void
  runLoading?: boolean
  saveLoading?: boolean
  copyDisabled?: boolean
  deleteDisabled?: boolean
  deleteLoading?: boolean
  workflowName?: string
}

export default function FlowToolbar({
  onRun,
  onSave,
  onCopy,
  onExport,
  onImport,
  onArrange,
  onOpenNodePalette,
  onOpenWorkflowFolders,
  onNewWorkflow,
  onDeleteWorkflow,
  runLoading,
  saveLoading,
  copyDisabled,
  deleteDisabled,
  deleteLoading,
  workflowName,
}: Props) {
  const arrangeMenu: MenuProps = {
    items: ([1, 2, 3, 4] as ArrangeColumnCount[]).map((columnCount) => ({
      key: columnCount,
      label: `${columnCount} bước mỗi hàng`,
    })),
    onClick: ({ key }) => onArrange(Number(key) as ArrangeColumnCount),
  }

  return (
    <div className="flex w-full min-w-0 flex-col gap-2">
      <div className="w-full truncate rounded-lg border border-blue-100 bg-blue-50 px-3 py-2 text-sm font-semibold text-blue-900" title={workflowName || undefined}>{workflowName || 'Luồng mới'}</div>
      <div className="flex w-full min-w-0 flex-wrap items-center gap-1.5 2xl:flex-nowrap 2xl:overflow-x-auto">
      <ActionButton className="!w-10 !p-0 2xl:hidden" icon={<FolderOutlined />} onClick={onOpenWorkflowFolders} aria-label="Chọn luồng chạy" />
      <ActionButton
        className="!w-10 !p-0 2xl:hidden"
        icon={<AppstoreAddOutlined />}
        onClick={onOpenNodePalette}
        aria-label="Mở danh sách bước"
      />

      <ActionButton variant="secondary" className="!w-10 !p-0" icon={<FileAddOutlined />} onClick={onNewWorkflow} aria-label="Tạo flow mới" />
      <ActionButton variant="danger" className="!w-10 !p-0" icon={<DeleteOutlined />} onClick={onDeleteWorkflow} disabled={deleteDisabled} loading={deleteLoading} aria-label="Xóa flow" />

      <ActionButton icon={<PlayCircleOutlined />} responsiveIconOnly onClick={onRun} disabled={runLoading} aria-label="Chạy thử">
        {runLoading ? 'Đang chạy...' : 'Chạy thử'}
      </ActionButton>

      <ActionButton icon={<SaveOutlined />} responsiveIconOnly onClick={onSave} disabled={saveLoading} aria-label="Lưu luồng chạy">
        {saveLoading ? 'Đang lưu...' : 'Lưu'}
      </ActionButton>

      <ActionButton
        icon={<CopyOutlined />}
        responsiveIconOnly
        variant="secondary"
        onClick={onCopy}
        disabled={copyDisabled || saveLoading}
        aria-label="Sao chép luồng chạy"
      >
        Sao chép
      </ActionButton>

      <ActionButton icon={<DownloadOutlined />} responsiveIconOnly onClick={onExport} aria-label="Xuất JSON">
        Xuất JSON
      </ActionButton>

      <ActionButton icon={<UploadOutlined />} responsiveIconOnly variant="secondary" onClick={onImport} aria-label="Nhập JSON">
        Nhập JSON
      </ActionButton>

      <Dropdown menu={arrangeMenu} trigger={['click']}>
        <ActionButton responsiveIconOnly variant="secondary" icon={<ApartmentOutlined />} aria-label="Sắp xếp các bước">
          Sắp xếp bước
        </ActionButton>
      </Dropdown>

      </div>
    </div>
  )
}
