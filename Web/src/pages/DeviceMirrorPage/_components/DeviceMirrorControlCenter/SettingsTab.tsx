import { Slider } from 'antd'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'

type Props = {
  value: DeviceMirrorDisplaySettings
  onChange: (value: DeviceMirrorDisplaySettings) => void
}

const controls = [
  { key: 'activeWidth' as const, label: 'Kích thước lớn', min: 280, max: 480, step: 10 },
  { key: 'inactiveWidth' as const, label: 'Kích thước nhỏ', min: 160, max: 300, step: 10 },
  { key: 'inactiveQuality' as const, label: 'Chất lượng nhỏ', min: 0, max: 3, step: 1 },
  { key: 'inactiveFps' as const, label: 'Tốc độ khung nhỏ', min: 5, max: 60, step: 5 },
  { key: 'deviceLabelOpacity' as const, label: 'Độ trong suốt mã máy', min: 0.05, max: 1, step: 0.05 },
  { key: 'screenGap' as const, label: 'Khoảng cách màn hình nhỏ', min: 8, max: 32, step: 4 },
]

const qualityOptions = [
  { label: 'Thấp', value: 480 },
  { label: 'Trung bình', value: 720 },
  { label: 'Cao', value: 1080 },
  { label: 'Siêu cao', value: 1600 },
]

const getQualityValue = (quality: number) => {
  if (quality <= 560) return 480
  if (quality <= 880) return 720
  if (quality <= 1320) return 1080
  return 1600
}

const getQualityIndex = (quality: number) => qualityOptions.findIndex((option) => option.value === getQualityValue(quality))

export default function SettingsTab({ value, onChange }: Props) {
  return (
    <div className="py-3">
      <div className="divide-y divide-[#D8EBFF]">
        <div className="space-y-3 p-3">
          {controls.map((control) => (
            <div key={control.key} className="grid grid-cols-[175px_1fr] items-center gap-3">
              <span className="text-sm text-[var(--text-secondary)]">{control.label}</span>
              {control.key === 'inactiveQuality' ? (
                <Slider
                  className="!m-0"
                  min={0}
                  max={qualityOptions.length - 1}
                  step={1}
                  value={getQualityIndex(value.inactiveQuality)}
                  tooltip={{
                    formatter: (qualityIndex) => {
                      const option = qualityOptions[qualityIndex ?? 0]
                      return `${option.label}: ${option.value}`
                    },
                  }}
                  onChange={(qualityIndex) => onChange({ ...value, inactiveQuality: qualityOptions[qualityIndex].value })}
                />
              ) : (
                <Slider
                  className="!m-0"
                  min={control.min}
                  max={control.max}
                  step={control.step}
                  value={value[control.key]}
                  onChange={(nextValue) => onChange({ ...value, [control.key]: nextValue })}
                />
              )}
            </div>
          ))}
        </div>

        <VisibilityRow
          label="Hiển thị theo Luồng"
          visible={value.groupByWorkflow}
          onChange={(groupByWorkflow) => onChange({ ...value, groupByWorkflow })}
          onText="Bật"
          offText="Tắt"
        />
        <VisibilityRow
          label="Hiển thị mã máy"
          visible={value.deviceCodeVisible}
          onChange={(deviceCodeVisible) => onChange({ ...value, deviceCodeVisible })}
        />
        <VisibilityRow
          label="Hiển thị Device ID"
          visible={value.deviceIdVisible}
          onChange={(deviceIdVisible) => onChange({ ...value, deviceIdVisible })}
        />
        <VisibilityRow
          label="Hiển thị code đang chạy"
          visible={value.runningCodeVisible}
          onChange={(runningCodeVisible) => onChange({ ...value, runningCodeVisible })}
        />

        <div className="grid grid-cols-[175px_1fr] items-center gap-3 p-3">
          <span className="text-sm text-[var(--text-secondary)]">Màu mã máy và Device ID</span>
          <div className="flex flex-wrap gap-1.5">
            {['#ffffff', '#ec4899', '#c465ef', '#8b6ee8', '#2d9cdb', '#38BDF8', '#38c793', '#52d126', '#eab52b'].map((color) => (
              <button
                key={color}
                type="button"
                aria-label={`Chọn màu ${color}`}
                onClick={() => onChange({ ...value, deviceLabelColor: color })}
                className={`h-6 w-6 rounded-md border shadow-sm ${value.deviceLabelColor.toLowerCase() === color.toLowerCase() ? 'ring-2 ring-blue-500 ring-offset-1' : 'border-slate-200'}`}
                style={{ backgroundColor: color }}
              />
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}

function VisibilityRow({ label, visible, onChange, onText = 'Hiển thị', offText = 'Ẩn' }: {
  label: string
  visible: boolean
  onChange: (visible: boolean) => void
  onText?: string
  offText?: string
}) {
  return (
    <div className="grid grid-cols-[175px_1fr] items-center gap-3 p-3">
      <span className="text-sm text-[var(--text-secondary)]">{label}</span>
      <div className="flex">
        <button
          type="button"
          onClick={() => onChange(true)}
          className={`rounded-l-lg border px-3 py-1.5 text-xs font-medium ${visible ? 'border-blue-600 bg-blue-600 text-white' : 'border-[#AAD6FF] bg-white text-slate-600'}`}
        >
          {onText}
        </button>
        <button
          type="button"
          onClick={() => onChange(false)}
          className={`rounded-r-lg border border-l-0 px-3 py-1.5 text-xs font-medium ${!visible ? 'border-blue-600 bg-blue-600 text-white' : 'border-[#AAD6FF] bg-white text-slate-600'}`}
        >
          {offText}
        </button>
      </div>
    </div>
  )
}
