import { Checkbox, Form } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { DeviceModel } from '@/types/devices.types'

type SelectOption = { label: string; value: string }

type Props = {
  countryOptions: SelectOption[]
  carrierOptions: SelectOption[]
  optionLoading: boolean
  isFakeSim?: boolean
  isUseManualWifiName?: boolean
  randomInfo: DeviceModel | null
}

export const DEVICE_RANDOM_TITLE_CLASS =
  'bg-[linear-gradient(135deg,var(--theme-primary)_0%,var(--theme-accent)_100%)] bg-clip-text text-transparent'
const checkboxClass = '!items-center font-medium text-slate-700'

const checkboxOptions = [
  ['isAutoRandom', 'Tự random (không dùng DB)'],
  ['resetFactory', 'Khôi phục cài đặt gốc sau khi đổi'],
  ['setMediaVolumeAfterChange', 'Tăng âm lượng media'],
  ['selectPassSafetyNetDevice', 'Pass SafetyNet Device'],
  ['isFakeSim', 'Fake Sim Info'],
  ['isFakeDeviceMacAddress', 'Fake MAC Address'],
  ['isFakeWifiMacAddress', 'Fake Wifi MAC Address'],
  ['isRemoveGGAccountOnChanger', 'Logout gmail trước khi change'],
  ['isNotWipeGGAccountOnChanger', 'Không wipe google data khi change'],
  ['isUnInstallOnChanger', 'Gỡ ứng dụng khi change'],
  ['isRandomCarrier', 'Random Carrier By Country'],
  ['isChangeTimeZone', 'Change Timezone'],
  ['isFakeLocation', 'Fake Location'],
  ['isUseManualWifiName', 'Manual Wifi Name'],
] as const

const resultFields = [
  ['brand', 'Brand'],
  ['manufacturer', 'Manufacturer'],
  ['model', 'Mẫu máy'],
  ['release', 'Android Release'],
] as const

const fullWidthResultFields = [
  ['androidId', 'Android ID'],
  ['simPhoneNumber', 'Phone Number'],
  ['imei', 'IMEI'],
  ['imei1', 'IMEI 1'],
  ['wifiSSID', 'Wifi SSID'],
  ['simOperatorNumeric', 'Sim Code'],
  ['iccid', 'ICCID'],
  ['imsi', 'IMSI'],
] as const

function SectionHeader({ title, description, badge }: { title: string; description: string; badge: React.ReactNode }) {
  return (
    <div className="mb-4 flex items-center justify-between border-b border-slate-100 pb-3">
      <div>
        <div className={`text-base font-bold ${DEVICE_RANDOM_TITLE_CLASS}`}>{title}</div>
        <div className="mt-1 text-xs text-slate-500">{description}</div>
      </div>
      {badge}
    </div>
  )
}

function RandomFilterSection({ countryOptions, carrierOptions, optionLoading }: Pick<Props, 'countryOptions' | 'carrierOptions' | 'optionLoading'>) {
  return (
    <div className="xl:col-span-4">
      <div className="h-full rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <SectionHeader title="Bộ lọc ngẫu nhiên" description="Lọc brand, model, OS, SIM carrier." badge={<Badge tone="blue">Step 1</Badge>} />
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-1 2xl:grid-cols-2">
          <FloatingField name="searchBrand" label="Brand" style={STYLES.DEFAULT} config={{ allowClear: true }} />
          <FloatingField name="searchModel" label="Mẫu máy" style={STYLES.DEFAULT} config={{ allowClear: true }} />
          <div className="col-span-full">
            <FloatingField name="searchRelease" label="Android OS" style={STYLES.DEFAULT} config={{ allowClear: true }} />
          </div>
          <div className="col-span-full">
            <FloatingField
              name="countryCode"
              label="Quốc gia"
              type="select"
              options={countryOptions}
              style={STYLES.DEFAULT}
              config={{ select: { showSearch: true }, loading: optionLoading }}
            />
          </div>
          <div className="col-span-full">
            <FloatingField
              name="carrierValue"
              label="Nhà mạng"
              type="select"
              options={carrierOptions}
              style={STYLES.DEFAULT}
              config={{ select: { showSearch: true }, loading: optionLoading }}
            />
          </div>
        </div>
      </div>
    </div>
  )
}

function RandomOptionsSection({ isFakeSim, isUseManualWifiName }: Pick<Props, 'isFakeSim' | 'isUseManualWifiName'>) {
  return (
    <div className="xl:col-span-4">
      <div className="h-full rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <SectionHeader title="Options" description="Bật/tắt các tuỳ chọn khi random và change." badge={<Badge tone="blue">Step 2</Badge>} />
        <div className="grid grid-cols-1 gap-3">
          {checkboxOptions.map(([name, label]) => (
            <div key={name}>
              <Form.Item name={name} valuePropName="checked" className="!mb-2">
                <Checkbox className={checkboxClass}>{label}</Checkbox>
              </Form.Item>
              {name === 'isFakeSim' && isFakeSim && (
                <FloatingField name="fixedSimCode" label="Fixed Sim Code" style={STYLES.DEFAULT} config={{ allowClear: true }} />
              )}
              {name === 'isUseManualWifiName' && isUseManualWifiName && (
                <FloatingField name="wifiName" label="Wifi Name" style={STYLES.DEFAULT} config={{ allowClear: true }} />
              )}
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}

function RandomResultSection({ randomInfo }: Pick<Props, 'randomInfo'>) {
  return (
    <div className="xl:col-span-4">
      <div className="h-full rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <SectionHeader
          title="Kết quả ngẫu nhiên"
          description="Thông tin có thể chỉnh trước khi change."
          badge={<Badge tone={randomInfo ? 'success' : 'default'}>Kết quả</Badge>}
        />
        {!randomInfo && (
          <div className="mb-4 rounded-2xl border border-dashed border-slate-300 bg-slate-50 px-4 py-5 text-center text-sm text-slate-500">
            Bấm <span className="font-semibold text-amber-600">Tạo thông tin</span> để tạo thông tin mới.
          </div>
        )}
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-1 2xl:grid-cols-2">
          {resultFields.map(([name, label]) => (
            <FloatingField key={name} name={name} label={label} style={STYLES.DEFAULT} />
          ))}
          {fullWidthResultFields.map(([name, label]) => (
            <div key={name} className="col-span-full">
              <FloatingField name={name} label={label} style={STYLES.DEFAULT} />
            </div>
          ))}
          <div className="col-span-full grid grid-cols-1 gap-4 sm:grid-cols-2">
            <FloatingField name="latitude" label="Latitude" style={STYLES.DEFAULT} />
            <FloatingField name="longitude" label="Longitude" style={STYLES.DEFAULT} />
          </div>
        </div>
      </div>
    </div>
  )
}

export default function RandomFormSections(props: Props) {
  return (
    <div className="grid grid-cols-1 gap-4 xl:grid-cols-12">
      <RandomFilterSection {...props} />
      <RandomOptionsSection {...props} />
      <RandomResultSection {...props} />
    </div>
  )
}
