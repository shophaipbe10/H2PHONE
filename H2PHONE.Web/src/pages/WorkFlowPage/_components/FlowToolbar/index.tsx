import GradientButton from '@/components/GradientButton'
import {
  ApartmentOutlined,
  AppstoreAddOutlined,
  CopyOutlined,
  DownloadOutlined,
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
  runLoading?: boolean
  saveLoading?: boolean
  copyDisabled?: boolean
}

export default function FlowToolbar({
  onRun,
  onSave,
  onCopy,
  onExport,
  onImport,
  onArrange,
  onOpenNodePalette,
  runLoading,
  saveLoading,
  copyDisabled,
}: Props) {
  const arrangeMenu: MenuProps = {
    items: ([1, 2, 3, 4] as ArrangeColumnCount[]).map((columnCount) => ({
      key: columnCount,
      label: `${columnCount} bước mỗi hàng`,
    })),
    onClick: ({ key }) => onArrange(Number(key) as ArrangeColumnCount),
  }

  return (
    <div className="flex flex-wrap items-center gap-1.5">
      <GradientButton
        className="!w-10 !p-0 lg:hidden"
        icon={<AppstoreAddOutlined />}
        onClick={onOpenNodePalette}
        aria-label="Mở danh sách bước"
      />

      <GradientButton icon={<PlayCircleOutlined />} responsiveIconOnly onClick={onRun} disabled={runLoading} aria-label="Chạy thử">
        {runLoading ? 'Đang chạy...' : 'Chạy thử'}
      </GradientButton>

      <GradientButton icon={<SaveOutlined />} responsiveIconOnly onClick={onSave} disabled={saveLoading} aria-label="Lưu luồng chạy">
        {saveLoading ? 'Đang lưu...' : 'Lưu'}
      </GradientButton>

      <GradientButton
        icon={<CopyOutlined />}
        responsiveIconOnly
        variant="secondary"
        onClick={onCopy}
        disabled={copyDisabled || saveLoading}
        aria-label="Sao chép luồng chạy"
      >
        Sao chép
      </GradientButton>

      <GradientButton icon={<DownloadOutlined />} responsiveIconOnly onClick={onExport} aria-label="Xuất JSON">
        Xuất JSON
      </GradientButton>

      <GradientButton icon={<UploadOutlined />} responsiveIconOnly variant="secondary" onClick={onImport} aria-label="Nhập JSON">
        Nhập JSON
      </GradientButton>

      <Dropdown menu={arrangeMenu} trigger={['click']}>
        <GradientButton responsiveIconOnly variant="secondary" icon={<ApartmentOutlined />} aria-label="Sắp xếp các bước">
          Sắp xếp bước
        </GradientButton>
      </Dropdown>
    </div>
  )
}
