import GradientButton from '@/components/GradientButton'
import { DownloadOutlined, PlayCircleOutlined, SaveOutlined, UploadOutlined } from '@ant-design/icons'

type Props = {
  onRun: () => void
  onSave: () => void
  onExport: () => void
  onImport: () => void
  runLoading?: boolean
  saveLoading?: boolean
}

export default function FlowToolbar({ onRun, onSave, onExport, onImport, runLoading, saveLoading }: Props) {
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
    </div>
  )
}
