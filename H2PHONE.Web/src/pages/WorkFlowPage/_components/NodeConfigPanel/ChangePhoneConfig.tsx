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

  changeDeviceInfo: true,
  resetFactory: false,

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
        Node này chỉ lưu cấu hình change phone. Device sẽ được chọn ở trang Thiết bị khi chạy workflow.
      </div>

      <div className={cardClassName}>
        <div className="mb-3 text-sm font-bold text-[var(--text-primary)]">Cấu hình chính</div>

        <div className="flex flex-col gap-4">
          <Form.Item name="changeDeviceInfo" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Đổi thông tin thiết bị</Checkbox>
          </Form.Item>

          <Form.Item name="resetFactory" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Reset factory sau khi đổi</Checkbox>
          </Form.Item>
        </div>
      </div>

      <div className={cardClassName}>
        <div className="mb-3 text-sm font-bold text-[var(--text-primary)]">Country / Carrier</div>

        <div className="flex flex-col gap-4">
          <FloatingField
            name="countryCode"
            label="Country"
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
            label="Carrier"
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
        <div className="mb-3 text-sm font-bold text-[var(--text-primary)]">Options random / change</div>

        <div className="flex flex-col gap-4">
          <Form.Item name="selectPassSafetyNetDevice" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Pass SafetyNet Device</Checkbox>
          </Form.Item>

          <Form.Item name="isFakeSim" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Fake Sim Info</Checkbox>
          </Form.Item>

          {isFakeSim && (
            <FloatingField
              name="fixedSimCode"
              label="Fixed Sim Code"
              style={STYLES.DEFAULT}
              config={{
                allowClear: true,
              }}
            />
          )}

          <Form.Item name="isFakeDeviceMacAddress" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Fake MAC Address</Checkbox>
          </Form.Item>

          <Form.Item name="isFakeWifiMacAddress" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Fake Wifi MAC Address</Checkbox>
          </Form.Item>

          <Form.Item name="isRemoveGGAccountOnChanger" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Logout gmail trước khi change</Checkbox>
          </Form.Item>

          <Form.Item name="isNotWipeGGAccountOnChanger" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Không wipe google data khi change</Checkbox>
          </Form.Item>

          <Form.Item name="isUnInstallOnChanger" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Gỡ ứng dụng khi change</Checkbox>
          </Form.Item>

          <Form.Item name="isRandomCarrier" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Random Carrier By Country</Checkbox>
          </Form.Item>

          <Form.Item name="isChangeTimeZone" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Change Timezone</Checkbox>
          </Form.Item>

          <Form.Item name="isFakeLocation" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Fake Location</Checkbox>
          </Form.Item>

          <Form.Item name="isUseManualWifiName" valuePropName="checked" className={checkboxItemClassName}>
            <Checkbox>Manual Wifi Name</Checkbox>
          </Form.Item>

          {isUseManualWifiName && (
            <FloatingField
              name="wifiName"
              label="Wifi Name"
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
