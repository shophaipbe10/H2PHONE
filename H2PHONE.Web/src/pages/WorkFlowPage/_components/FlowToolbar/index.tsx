import GradientButton from '@/components/GradientButton'
import { ApartmentOutlined, DownloadOutlined, PlayCircleOutlined, SaveOutlined, UploadOutlined } from '@ant-design/icons'
import { Dropdown, type MenuProps } from 'antd'

export type ArrangeColumnCount = 1 | 2 | 3 | 4

type Props = {
  onRun: () => void
  onSave: () => void
  onExport: () => void
  onImport: () => void
  onArrange: (columnCount: ArrangeColumnCount) => void
  runLoading?: boolean
  saveLoading?: boolean
}

export default function FlowToolbar({ onRun, onSave, onExport, onImport, onArrange, runLoading, saveLoading }: Props) {
  const arrangeMenu: MenuProps = {
    items: ([1, 2, 3, 4] as ArrangeColumnCount[]).map((columnCount) => ({
      key: columnCount,
      label: `${columnCount} node mỗi hàng`,
    })),
    onClick: ({ key }) => onArrange(Number(key) as ArrangeColumnCount),
  }

  return (
    <div className="absolute left-4 top-4 z-10 flex flex-wrap items-center gap-2">
      <GradientButton onClick={onRun} disabled={runLoading}>
        <PlayCircleOutlined />
        <span className="ml-2">{runLoading ? 'Đang chạy...' : 'Chạy thử'}</span>
      </GradientButton>

      <GradientButton onClick={onSave} disabled={saveLoading}>
        <SaveOutlined />
        <span className="ml-2">{saveLoading ? 'Đang lưu...' : 'Lưu'}</span>
      </GradientButton>

      <GradientButton onClick={onExport}>
        <DownloadOutlined />
        <span className="ml-2">Xuất JSON</span>
      </GradientButton>

      <GradientButton variant="secondary" onClick={onImport}>
        <UploadOutlined />
        <span className="ml-2">Nhập JSON</span>
      </GradientButton>

      <Dropdown menu={arrangeMenu} trigger={['click']}>
        <GradientButton variant="secondary" icon={<ApartmentOutlined />}>
          Sắp xếp node
        </GradientButton>
      </Dropdown>
    </div>
  )
}
