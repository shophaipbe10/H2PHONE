import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import { useGetCarriersQuery, useGetCountriesQuery } from '@/services/options.service'
import { Checkbox, Form } from 'antd'
import { useEffect, useMemo } from 'react'
import type { ChangePhoneConfig as ChangePhoneConfigType } from '../../../../types/workFlow.type'

type Props = {
  value?: ChangePhoneConfigType
  onChange: (value: ChangePhoneConfigType) => void
}

const defaultChangePhoneConfig: ChangePhoneConfigType = {
  fixedSimCode: '',

  countryCode: 'vn',
  countryName: '',
  carrierValue: undefined,
  carrierName: '',
  carrierMnc: '',

  resetFactory: false,
  setMediaVolumeAfterChange: false,

  isAutoRandom: false,
  isFakeSim: true,
  selectPassSafetyNetDevice: true,
  isFakeDeviceMacAddress: true,
  isFakeWifiMacAddress: true,
  isRemoveGGAccountOnChanger: false,
  isNotWipeGGAccountOnChanger: false,
  isUnInstallOnChanger: false,
  isRandomCarrier: true,
  isChangeTimeZone: true,
  isFakeLocation: true,
  isUseManualWifiName: false,
  wifiName: '',
}

const cardClassName = 'rounded-xl border border-[#AAD6FF] bg-white p-3 shadow-[0px_4px_4px_0px_#ACC9FF99]'

const checkboxItemClassName = '!mb-0'

export default function ChangePhoneConfig({ value, onChange }: Props) {
  const [form] = Form.useForm<ChangePhoneConfigType>()

  const selectedCountryCode = Form.useWatch('countryCode', form)
  const isFakeSim = Form.useWatch('isFakeSim', form)
  const isUseManualWifiName = Form.useWatch('isUseManualWifiName', form)

  const { data: countries = [], isLoading: isLoadingCountries } = useGetCountriesQuery()

  const { data: carriers = [], isLoading: isLoadingCarriers } = useGetCarriersQuery(selectedCountryCode, {
    skip: !selectedCountryCode,
  })

  const countryOptions = useMemo(() => {
    return countries.map((item: any) => ({
      label: item.countryName || item.countryCode,
      value: item.countryCode,
      raw: item,
    }))
  }, [countries])

  const carrierOptions = useMemo(() => {
    return carriers.map((item: any) => ({
      label: `${item.name}-${item.mnc}`,
      value: `${item.name}|${item.mnc}`,
      raw: item,
    }))
  }, [carriers])

  useEffect(() => {
    form.setFieldsValue({
      ...defaultChangePhoneConfig,
      ...value,
    })
  }, [value, form])

  const handleValuesChange = (changedValues: Partial<ChangePhoneConfigType>, allValues: ChangePhoneConfigType) => {
    const isCountryChanged = Object.prototype.hasOwnProperty.call(changedValues, 'countryCode')

    const countryRaw = countryOptions.find((item) => item.value === allValues.countryCode)?.raw

    const carrierRaw = carrierOptions.find((item) => item.value === allValues.carrierValue)?.raw

    const nextValues: ChangePhoneConfigType = {
      ...allValues,
      countryName: countryRaw?.countryName || allValues.countryName || '',
    }

    if (isCountryChanged) {
      nextValues.carrierValue = undefined
      nextValues.carrierName = ''
      nextValues.carrierMnc = ''

      form.setFieldsValue({
        carrierValue: undefined,
        carrierName: '',
        carrierMnc: '',
        countryName: countryRaw?.countryName || '',
      })
    } else {
      nextValues.carrierName = carrierRaw?.name || allValues.carrierName || ''

      nextValues.carrierMnc = carrierRaw?.mnc || allValues.carrierMnc || ''
    }

    onChange(nextValues)
  }

  return (
    <Form form={form} layout="vertical" onValuesChange={handleValuesChange} className="flex w-full flex-col gap-4">
      <div className="rounded-xl border border-[#AAD6FF] bg-[var(--bg-layout)] p-3 text-xs leading-5 text-[var(--text-tertiary)] shadow-[0px_4px_4px_0px_#ACC9FF99]">
        Bước này chỉ lưu cấu hình đổi thông tin điện thoại. Thiết bị sẽ được chọn ở trang Thiết bị khi chạy luồng.
      </div>

      <div className={cardClassName}>
        <div className="mb-3 text-sm font-bold text-[var(--text-primary)]">Cấu hình chính</div>

        <div className="flex flex-col gap-4">
          <Form.Item name="isAutoRandom" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Tự random (không dùng DB)</Checkbox>
          </Form.Item>

          <Form.Item name="resetFactory" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Khôi phục cài đặt gốc sau khi đổi</Checkbox>
          </Form.Item>

        </div>
      </div>

      <div className={cardClassName}>
        <div className="mb-3 text-sm font-bold text-[var(--text-primary)]">Quốc gia / Nhà mạng</div>

        <div className="flex flex-col gap-4">
          <FloatingField
            name="countryCode"
            label="Quốc gia"
            type="select"
            options={countryOptions}
            style={STYLES.DEFAULT}
            config={{
              select: {
                showSearch: true,
              },
              loading: isLoadingCountries,
              allowClear: true,
            }}
          />

          <FloatingField
            name="carrierValue"
            label="Nhà mạng"
            type="select"
            options={carrierOptions}
            style={STYLES.DEFAULT}
            config={{
              select: {
                showSearch: true,
              },
              loading: isLoadingCarriers,
              allowClear: true,
            }}
          />
        </div>
      </div>

      <div className={cardClassName}>
        <div className="mb-3 text-sm font-bold text-[var(--text-primary)]">Tùy chọn tạo ngẫu nhiên / thay đổi</div>

        <div className="flex flex-col gap-4">
          <Form.Item name="selectPassSafetyNetDevice" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Vượt kiểm tra SafetyNet của thiết bị</Checkbox>
          </Form.Item>

          <Form.Item name="setMediaVolumeAfterChange" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Tăng âm lượng media</Checkbox>
          </Form.Item>

          <Form.Item name="isFakeSim" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Giả lập thông tin SIM</Checkbox>
          </Form.Item>

          {isFakeSim && (
            <FloatingField
              name="fixedSimCode"
              label="Mã SIM cố định"
              style={STYLES.DEFAULT}
              config={{
                allowClear: true,
              }}
            />
          )}

          <Form.Item name="isFakeDeviceMacAddress" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Giả lập địa chỉ MAC</Checkbox>
          </Form.Item>

          <Form.Item name="isFakeWifiMacAddress" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Giả lập địa chỉ MAC Wi-Fi</Checkbox>
          </Form.Item>

          <Form.Item name="isRemoveGGAccountOnChanger" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Đăng xuất Gmail trước khi thay đổi</Checkbox>
          </Form.Item>

          <Form.Item name="isNotWipeGGAccountOnChanger" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Không xóa dữ liệu Google khi thay đổi</Checkbox>
          </Form.Item>

          <Form.Item name="isUnInstallOnChanger" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Gỡ ứng dụng khi thay đổi</Checkbox>
          </Form.Item>

          <Form.Item name="isRandomCarrier" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Chọn ngẫu nhiên nhà mạng</Checkbox>
          </Form.Item>

          <Form.Item name="isChangeTimeZone" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Thay đổi múi giờ</Checkbox>
          </Form.Item>

          <Form.Item name="isFakeLocation" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Giả lập vị trí</Checkbox>
          </Form.Item>

          <Form.Item name="isUseManualWifiName" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Nhập tên Wi-Fi thủ công</Checkbox>
          </Form.Item>

          {isUseManualWifiName && (
            <FloatingField
              name="wifiName"
              label="Tên Wi-Fi"
              style={STYLES.DEFAULT}
              config={{
                allowClear: true,
              }}
            />
          )}
        </div>
      </div>
    </Form>
  )
}
