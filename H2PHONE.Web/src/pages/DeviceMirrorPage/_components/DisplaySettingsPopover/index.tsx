import { ControlOutlined } from '@ant-design/icons'
import { Popover, Slider } from 'antd'
import ActionButton from '@/components/ActionButton'
import type { DeviceMirrorDisplaySettings } from '@/types/deviceMirror.types'

type Props = {
  value: DeviceMirrorDisplaySettings
  onChange: (value: DeviceMirrorDisplaySettings) => void
}

const defaults: DeviceMirrorDisplaySettings = { activeWidth: 360, inactiveWidth: 240, inactiveQuality: 960, inactiveFps: 30 }

export default function DisplaySettingsPopover({ value, onChange }: Props) {
  const content = (
    <div className="w-[min(280px,calc(100vw-32px))] p-1">
      <div className="mb-4 border-b border-[#D8EBFF] pb-3">
        <div className="font-semibold text-[var(--text-primary)]">Hiển thị màn hình</div>
        <div className="mt-1 text-xs text-[var(--text-tertiary)]">Tối ưu máy active và các màn hình xem nhanh.</div>
      </div>
      <div className="space-y-4">
        {[
          { key: 'activeWidth' as const, label: 'Kích thước lớn', min: 280, max: 480, step: 10, suffix: 'px' },
          { key: 'inactiveWidth' as const, label: 'Kích thước nhỏ', min: 160, max: 300, step: 10, suffix: 'px' },
          { key: 'inactiveQuality' as const, label: 'Chất lượng nhỏ', min: 480, max: 1600, step: 80, suffix: 'p' },
          { key: 'inactiveFps' as const, label: 'Tốc độ khung nhỏ', min: 5, max: 60, step: 5, suffix: ' FPS' },
        ].map((setting) => (
          <label key={setting.key} className="block">
            <div className="flex items-center justify-between text-sm text-[var(--text-tertiary)]">
              <span>{setting.label}</span>
              <strong className="text-[var(--theme-primary)]">{value[setting.key]}{setting.suffix}</strong>
            </div>
            <Slider min={setting.min} max={setting.max} step={setting.step} value={value[setting.key]} onChange={(nextValue) => onChange({ ...value, [setting.key]: nextValue })} />
          </label>
        ))}
      </div>
      <ActionButton className="mt-2 w-full" variant="neutral" size="sm" onClick={() => onChange(defaults)}>
        Đặt lại mặc định
      </ActionButton>
    </div>
  )

  return (
    <Popover rootClassName="device-mirror-display-settings" trigger="click" placement="bottomRight" content={content}>
      <ActionButton variant="neutral" icon={<ControlOutlined />}>Kích thước</ActionButton>
    </Popover>
  )
}
