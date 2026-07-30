import { CloseOutlined, ExperimentOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { Checkbox, Form, Modal, message } from 'antd'
import { useEffect, useMemo, useRef } from 'react'
import type { DeviceConfigModel, DeviceModel, DeviceModelWithRealtime, RandomFormValues } from '@/types/devices.types'
import type { CarrierOption, CountryOption } from '@/types/countryOption.type'
import { useChangeDeviceInfoMutation, useRandomDeviceInfoMutation } from '@/services/devices.service'
import { getActionStatusColor, getActionStatusText, getDeviceKey } from '../../helper'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import Badge from '@/components/Badge'
import GradientButton from '@/components/GradientButton'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { notiError } from '@/utils/notiError'

type DeviceRandomModalProps = {
  open: boolean
  selectedDevice: DeviceModelWithRealtime | null
  selectedDeviceId: string
  savedConfig?: DeviceConfigModel
  randomInfo: DeviceModel | null
  countries: CountryOption[]
  carriers: CarrierOption[]
  optionLoading?: boolean
  randomLoading?: boolean
  changeLoading?: boolean
  onClose: () => void
  onRandomLoadingChange?: (loading: boolean) => void
  onChangeLoadingChange?: (loading: boolean) => void
  onRandomInfoChange: (info: DeviceModel | null) => void
  onCountryChange: (countryCode?: string) => void
}

export default function DeviceRandomModal({
  open,
  selectedDevice,
  selectedDeviceId,
  savedConfig,
  randomInfo,
  countries,
  carriers,
  optionLoading = false,
  randomLoading: externalRandomLoading,
  changeLoading: externalChangeLoading,
  onClose,
  onRandomLoadingChange,
  onChangeLoadingChange,
  onRandomInfoChange,
  onCountryChange,
}: DeviceRandomModalProps) {
  const [form] = Form.useForm<RandomFormValues>()

  const initializedDeviceIdRef = useRef<string>('')
  const lastCountryCodeRef = useRef<string | undefined>(undefined)
  const scrollBodyRef = useRef<HTMLDivElement | null>(null)

  const [randomDeviceInfo, { isLoading: isRandoming }] = useRandomDeviceInfoMutation()
  const [changeDeviceInfo, { isLoading: isChanging }] = useChangeDeviceInfoMutation()

  const selectedCountryCode = Form.useWatch('countryCode', form)
  const isFakeSim = Form.useWatch('isFakeSim', form)
  const isUseManualWifiName = Form.useWatch('isUseManualWifiName', form)

  const randomLoading = externalRandomLoading ?? isRandoming
  const changeLoading = externalChangeLoading ?? isChanging

  const titleGradientClass = 'bg-[linear-gradient(135deg,var(--theme-primary)_0%,var(--theme-accent)_100%)] bg-clip-text text-transparent'

  const checkboxClass = '!items-center font-medium text-slate-700'
  const fullWidthFieldClass = 'md:col-span-2 xl:col-span-1 2xl:col-span-2'

  const countryOptions = useMemo(() => {
    return countries.map((item: any) => ({
      label: item.countryName,
      value: item.countryCode,
    }))
  }, [countries])

  const carrierOptions = useMemo(() => {
    return carriers.map((item) => ({
      label: `${item.name}-${item.mnc}`,
      value: `${item.name}|${item.mnc}`,
      raw: item,
    }))
  }, [carriers])

  useEffect(() => {
    onRandomLoadingChange?.(isRandoming)
  }, [isRandoming, onRandomLoadingChange])

  useEffect(() => {
    onChangeLoadingChange?.(isChanging)
  }, [isChanging, onChangeLoadingChange])

  useEffect(() => {
    if (!open) {
      initializedDeviceIdRef.current = ''
      lastCountryCodeRef.current = undefined
      return
    }

    if (!selectedDevice || !selectedDeviceId) return
    if (initializedDeviceIdRef.current === selectedDeviceId) return

    const firstCountry = countries[0]
    const initialCountryCode = selectedDevice.countryCode || savedConfig?.countryCode || firstCountry?.countryCode

    initializedDeviceIdRef.current = selectedDeviceId
    lastCountryCodeRef.current = initialCountryCode

    form.resetFields()

    form.setFieldsValue({
      searchBrand: '',
      searchModel: '',
      searchRelease: '',
      fixedSimCode: savedConfig?.fixedSimCode || '',

      countryCode: initialCountryCode,

      isFakeSim: savedConfig?.isFakeSim ?? true,
      selectPassSafetyNetDevice: savedConfig?.selectPassSafetyNetDevice ?? true,
      isFakeDeviceMacAddress: savedConfig?.isFakeDeviceMacAddress ?? true,
      isFakeWifiMacAddress: savedConfig?.isFakeWifiMacAddress ?? true,
      isRemoveGGAccountOnChanger: savedConfig?.isRemoveGGAccountOnChanger ?? false,
      isNotWipeGGAccountOnChanger: savedConfig?.isNotWipeGGAccountOnChanger ?? false,
      isUnInstallOnChanger: savedConfig?.isUnInstallOnChanger ?? false,
      isRandomCarrier: savedConfig?.isRandomCarrier ?? true,
      isChangeTimeZone: savedConfig?.isChangeTimeZone ?? true,
      isFakeLocation: savedConfig?.isFakeLocation ?? true,
      isUseManualWifiName: savedConfig?.isUseManualWifiName ?? false,
      isAutoRandom: false,
      resetFactory: false,

      brand: selectedDevice.brand || '',
      manufacturer: selectedDevice.manufacturer || '',
      model: selectedDevice.model || '',
      release: selectedDevice.release || '',
      androidId: selectedDevice.androidId || '',
      imei: selectedDevice.imei || '',
      imei1: selectedDevice.imei1 || '',
      simOperatorNumeric: selectedDevice.simOperatorNumeric || '',
      iccid: selectedDevice.iccid || '',
      imsi: selectedDevice.imsi || '',
      simPhoneNumber: selectedDevice.simPhoneNumber || '',
      latitude: selectedDevice.latitude || '',
      longitude: selectedDevice.longitude || '',
      wifiName: savedConfig?.wifiName || '',
      wifiSSID: selectedDevice.wifiSSID || '',
    })

    if (initialCountryCode) {
      onCountryChange(initialCountryCode)
    }
  }, [open, selectedDeviceId, selectedDevice, countries, savedConfig, form, onCountryChange])

  useEffect(() => {
    if (!open) return
    if (!selectedCountryCode) return
    if (lastCountryCodeRef.current === selectedCountryCode) return

    lastCountryCodeRef.current = selectedCountryCode

    form.setFieldValue('carrierValue', undefined)
    onCountryChange(selectedCountryCode)
  }, [open, selectedCountryCode, form, onCountryChange])

  useEffect(() => {
    if (!open) return

    if (carriers.length === 0) {
      form.setFieldValue('carrierValue', undefined)
      return
    }

    const currentCarrierValue = form.getFieldValue('carrierValue')
    const isCurrentCarrierStillValid = carriers.some((item) => `${item.name}|${item.mnc}` === currentCarrierValue)

    if (isCurrentCarrierStillValid) return

    const deviceCarrierName = selectedDevice?.simOperatorName || ''
    const deviceSimCode = selectedDevice?.simOperatorNumeric || ''
    const savedCarrierName = savedConfig?.carrierName || ''

    const matchedCarrier = carriers.find((item) => {
      const sameSavedName = savedCarrierName ? item.name?.toLowerCase() === savedCarrierName.toLowerCase() : false
      const sameDeviceName = deviceCarrierName ? item.name?.toLowerCase() === deviceCarrierName.toLowerCase() : false
      const sameMnc = deviceSimCode ? deviceSimCode.endsWith(item.mnc) : false

      return sameSavedName || sameDeviceName || sameMnc
    })

    const nextCarrier = matchedCarrier || carriers[0]

    form.setFieldValue('carrierValue', `${nextCarrier.name}|${nextCarrier.mnc}`)
  }, [carriers, form, open, selectedDevice, savedConfig])

  const buildOptionsPayload = (values: RandomFormValues) => {
    const countryRaw = countries.find((item) => item.countryCode === values.countryCode)
    const carrierRaw = carrierOptions.find((item) => item.value === values.carrierValue)?.raw

    return {
      brand: values.searchBrand?.trim() || '',
      model: values.searchModel?.trim() || '',
      release: values.searchRelease?.trim() || '',

      countryCode: countryRaw?.countryCode,
      countryName: countryRaw?.countryName,
      carrierName: carrierRaw?.name,
      carrierMnc: carrierRaw?.mnc,
      fixedSimCode: values.fixedSimCode?.trim() || '',

      isFakeSim: !!values.isFakeSim,
      selectPassSafetyNetDevice: !!values.selectPassSafetyNetDevice,
      isFakeDeviceMacAddress: !!values.isFakeDeviceMacAddress,
      isFakeWifiMacAddress: !!values.isFakeWifiMacAddress,
      isRemoveGGAccountOnChanger: !!values.isRemoveGGAccountOnChanger,
      isNotWipeGGAccountOnChanger: !!values.isNotWipeGGAccountOnChanger,
      isUnInstallOnChanger: !!values.isUnInstallOnChanger,
      isRandomCarrier: !!values.isRandomCarrier,
      isChangeTimeZone: !!values.isChangeTimeZone,
      isFakeLocation: !!values.isFakeLocation,
      isUseManualWifiName: !!values.isUseManualWifiName,
      isAutoRandom: !!values.isAutoRandom,

      wifiName: values.wifiName,
    }
  }

  const handleClose = () => {
    onClose()
  }

  const handleRandom = async () => {
    if (!selectedDevice) return

    const deviceId = getDeviceKey(selectedDevice)

    if (!deviceId) {
      message.error('Thiếu mã thiết bị')
      return
    }

    try {
      const values = await form.validateFields()
      const payload = buildOptionsPayload(values)

      const info = await randomDeviceInfo({
        deviceId,
        body: payload,
      }).unwrap()

      onRandomInfoChange(info)

      form.setFieldsValue({
        ...values,

        brand: info.brand ?? values.brand,
        manufacturer: info.manufacturer ?? values.manufacturer,
        model: info.model ?? values.model,
        release: info.release ?? values.release,
        androidId: info.androidId ?? values.androidId,
        imei: info.imei ?? values.imei,
        imei1: info.imei1 ?? values.imei1,
        simOperatorNumeric: info.simOperatorNumeric ?? values.simOperatorNumeric,
        iccid: info.iccid ?? values.iccid,
        imsi: info.imsi ?? values.imsi,
        simPhoneNumber: info.simPhoneNumber ?? values.simPhoneNumber,
        latitude: info.latitude ?? values.latitude,
        longitude: info.longitude ?? values.longitude,
        wifiSSID: info.wifiSSID ?? values.wifiSSID,
      })

      message.success('Tạo thông tin ngẫu nhiên thành công')
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({
          error,
          form,
          scrollBody: scrollBodyRef.current,
        })
        return
      }

      notiError(error)
    }
  }

  const handleChange = async () => {
    if (!selectedDevice) return

    if (!randomInfo) {
      message.error('Bạn cần tạo thông tin ngẫu nhiên trước')
      return
    }

    const deviceId = getDeviceKey(selectedDevice)

    if (!deviceId) {
      message.error('Thiếu mã thiết bị')
      return
    }

    try {
      const values = await form.validateFields()
      const options = buildOptionsPayload(values)

      const tempInfo: DeviceModel = {
        ...randomInfo,

        deviceId,
        DeviceId: deviceId,

        brand: values.brand,
        Brand: values.brand,

        manufacturer: values.manufacturer,
        Manufacturer: values.manufacturer,

        model: values.model,
        Model: values.model,

        release: values.release,
        Release: values.release,

        androidId: values.androidId,
        AndroidId: values.androidId,

        imei: values.imei,
        Imei: values.imei,

        imei1: values.imei1,
        Imei1: values.imei1,

        simOperatorNumeric: values.simOperatorNumeric,
        SimOperatorNumeric: values.simOperatorNumeric,

        iccid: values.iccid,
        ICCID: values.iccid,

        imsi: values.imsi,
        IMSI: values.imsi,

        simPhoneNumber: values.simPhoneNumber,
        SimPhoneNumber: values.simPhoneNumber,

        latitude: values.latitude,
        Latitude: values.latitude,

        longitude: values.longitude,
        Longitude: values.longitude,

        wifiSSID: values.wifiSSID,
        WifiSSID: values.wifiSSID,
      }

      await changeDeviceInfo({
        deviceId,
        body: {
          tempInfo,
          options,
          resetFactory: !!values.resetFactory,
        },
      }).unwrap()

      message.success('Đã bắt đầu thay đổi thông tin thiết bị')
      handleClose()
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({
          error,
          form,
          scrollBody: scrollBodyRef.current,
        })
        return
      }

      notiError(error)
    }
  }

  const modalTitle = (
    <div className="border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 via-sky-50 to-indigo-50 px-5 py-4">
      <div className="flex items-start justify-between gap-4">
        <div className="flex min-w-0 flex-1 flex-col gap-3 md:flex-row md:items-center md:justify-between">
          <div className="flex min-w-0 items-center gap-3">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-xl text-white shadow-lg shadow-blue-100">
              <ExperimentOutlined />
            </div>

            <div className="min-w-0">
              <h3 className={`m-0 truncate text-lg font-bold ${titleGradientClass}`}>Tạo và thay đổi thông tin thiết bị</h3>
              <div className="mt-1 truncate text-sm font-normal text-slate-500">
                {selectedDevice?.deviceId || selectedDevice?.serialNo || 'Chưa chọn thiết bị'}
              </div>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Badge tone="blue">OS: {selectedDevice?.originOS ?? '-'}</Badge>
            <Badge tone="green">Loại điện thoại: {selectedDevice?.phoneType ?? '-'}</Badge>
            <Badge tone={getActionStatusColor(selectedDevice)}>{getActionStatusText(selectedDevice)}</Badge>
            <Badge tone={randomInfo ? 'success' : 'default'}>{randomInfo ? 'Đã tạo' : 'Chưa tạo'}</Badge>
          </div>
        </div>

        <button
          type="button"
          onClick={handleClose}
          aria-label="Đóng modal"
          className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-[#FEE4E2] text-[#D92D20] transition hover:bg-[#FECDCA]"
        >
          <CloseOutlined className="text-sm" />
        </button>
      </div>

      {selectedDevice?.errorMessage && (
        <div className="mt-3 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-sm font-normal text-red-600">
          {selectedDevice.errorMessage}
        </div>
      )}
    </div>
  )

  const modalFooter = (
    <div className="flex flex-col gap-3 border-t border-[#AAD6FF] bg-white px-5 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF] sm:flex-row sm:items-center sm:justify-between">
      <div className="text-xs leading-5 text-slate-500">
        {randomInfo
          ? 'Đã tạo thông tin ngẫu nhiên, có thể chỉnh lại trước khi thay đổi.'
          : 'Hãy tạo thông tin ngẫu nhiên để lấy thông tin thiết bị mới.'}
      </div>

      <div className="flex flex-wrap justify-end gap-2">
        <GradientButton variant="danger" onClick={handleClose} disabled={randomLoading || changeLoading}>
          Đóng
        </GradientButton>

        <GradientButton
          variant="warning"
          icon={<ThunderboltOutlined />}
          loading={randomLoading}
          disabled={changeLoading}
          onClick={handleRandom}
        >
          Tạo thông tin
        </GradientButton>

        <GradientButton
          variant="primary"
          icon={<ExperimentOutlined />}
          loading={changeLoading}
          disabled={!randomInfo || randomLoading}
          onClick={handleChange}
        >
          Thay đổi thiết bị
        </GradientButton>
      </div>
    </div>
  )

  return (
    <Modal
      rootClassName="device-random-modal"
      open={open}
      onCancel={handleClose}
      width={1180}
      centered
      destroyOnClose={false}
      closable={false}
      title={modalTitle}
      footer={modalFooter}
      styles={{
        header: {
          padding: 0,
          marginBottom: 0,
          borderBottom: 'none',
          background: 'transparent',
        },
        content: {
          padding: 0,
          overflow: 'hidden',
          borderRadius: 20,
          background: 'linear-gradient(169.83deg, #ffffff 0.21%, #e3f3ff 36.32%, #ffffff 80.97%)',
        },
        body: {
          padding: 0,
          background: 'transparent',
        },
        footer: {
          padding: 0,
          marginTop: 0,
          borderTop: 'none',
          background: 'transparent',
        },
      }}
    >
      <div ref={scrollBodyRef} className="max-h-[calc(100vh-210px)] overflow-y-auto bg-slate-50 px-3 py-4 sm:px-5 sm:py-5">
        <Form form={form} layout="vertical" className="device-random-form [&_.ant-form-item]:!mb-0 [&_.ant-select-single]:!h-10">
          <div className="grid grid-cols-1 gap-4 xl:grid-cols-12">
            <div className="xl:col-span-4">
              <div className="h-full rounded-3xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
                <div className="mb-4 flex items-center justify-between border-b border-slate-100 pb-3">
                  <div>
                    <div className={`text-base font-bold ${titleGradientClass}`}>Bộ lọc ngẫu nhiên</div>

                    <div className="mt-1 text-xs text-slate-500">Lọc brand, model, OS, SIM carrier.</div>
                  </div>

                  <Badge tone="blue">Step 1</Badge>
                </div>

                <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-1 2xl:grid-cols-2">
                  <FloatingField
                    name="searchBrand"
                    label="Brand"
                    style={STYLES.DEFAULT}
                    config={{
                      allowClear: true,
                    }}
                  />

                  <FloatingField
                    name="searchModel"
                    label="Mẫu máy"
                    style={STYLES.DEFAULT}
                    config={{
                      allowClear: true,
                    }}
                  />

                  <div className="col-span-full">
                    <FloatingField
                      name="searchRelease"
                      label="Android OS"
                      style={STYLES.DEFAULT}
                      config={{
                        allowClear: true,
                      }}
                    />
                  </div>

                  <div className="col-span-full">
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
                        loading: optionLoading,
                      }}
                    />
                  </div>

                  <div className="col-span-full">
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
                        loading: optionLoading,
                      }}
                    />
                  </div>
                </div>
              </div>
            </div>

            <div className="xl:col-span-4">
              <div className="h-full rounded-3xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
                <div className="mb-4 flex items-center justify-between border-b border-slate-100 pb-3">
                  <div>
                    <div className={`text-base font-bold ${titleGradientClass}`}>Options</div>
                    <div className="mt-1 text-xs text-slate-500">Bật/tắt các tuỳ chọn khi random và change.</div>
                  </div>

                  <Badge tone="blue">Step 2</Badge>
                </div>

                <div className="grid grid-cols-1 gap-3">
                  <Form.Item name="isAutoRandom" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Tự random (không dùng DB)</Checkbox>
                  </Form.Item>

                  <Form.Item name="resetFactory" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Khôi phục cài đặt gốc sau khi đổi</Checkbox>
                  </Form.Item>

                  <Form.Item name="selectPassSafetyNetDevice" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Pass SafetyNet Device</Checkbox>
                  </Form.Item>

                  <Form.Item name="isFakeSim" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Fake Sim Info</Checkbox>
                  </Form.Item>

                  {isFakeSim && (
                    <FloatingField name="fixedSimCode" label="Fixed Sim Code" style={STYLES.DEFAULT} config={{ allowClear: true }} />
                  )}

                  <Form.Item name="isFakeDeviceMacAddress" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Fake MAC Address</Checkbox>
                  </Form.Item>

                  <Form.Item name="isFakeWifiMacAddress" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Fake Wifi MAC Address</Checkbox>
                  </Form.Item>

                  <Form.Item name="isRemoveGGAccountOnChanger" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Logout gmail trước khi change</Checkbox>
                  </Form.Item>

                  <Form.Item name="isNotWipeGGAccountOnChanger" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Không wipe google data khi change</Checkbox>
                  </Form.Item>

                  <Form.Item name="isUnInstallOnChanger" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Gỡ ứng dụng khi change</Checkbox>
                  </Form.Item>

                  <Form.Item name="isRandomCarrier" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Random Carrier By Country</Checkbox>
                  </Form.Item>

                  <Form.Item name="isChangeTimeZone" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Change Timezone</Checkbox>
                  </Form.Item>

                  <Form.Item name="isFakeLocation" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Fake Location</Checkbox>
                  </Form.Item>

                  <Form.Item name="isUseManualWifiName" valuePropName="checked" className="!mb-2">
                    <Checkbox className={checkboxClass}>Manual Wifi Name</Checkbox>
                  </Form.Item>

                  {isUseManualWifiName && (
                    <FloatingField name="wifiName" label="Wifi Name" style={STYLES.DEFAULT} config={{ allowClear: true }} />
                  )}
                </div>
              </div>
            </div>

            <div className="xl:col-span-4">
              <div className="h-full rounded-3xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
                <div className="mb-4 flex items-center justify-between border-b border-blue-100 pb-3">
                  <div>
                    <div className={`text-base font-bold ${titleGradientClass}`}>Kết quả ngẫu nhiên</div>

                    <div className="mt-1 text-xs text-slate-500">Thông tin có thể chỉnh trước khi change.</div>
                  </div>

                  <Badge tone={randomInfo ? 'success' : 'default'}>Kết quả</Badge>
                </div>

                {!randomInfo && (
                  <div className="mb-4 rounded-2xl border border-dashed border-slate-300 bg-slate-50 px-4 py-5 text-center text-sm text-slate-500">
                    Bấm <span className="font-semibold text-amber-600">Tạo thông tin</span> để tạo thông tin mới.
                  </div>
                )}

                <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-1 2xl:grid-cols-2">
                  <FloatingField name="brand" label="Brand" style={STYLES.DEFAULT} />

                  <FloatingField name="manufacturer" label="Manufacturer" style={STYLES.DEFAULT} />

                  <FloatingField name="model" label="Mẫu máy" style={STYLES.DEFAULT} />

                  <FloatingField name="release" label="Android Release" style={STYLES.DEFAULT} />

                  <div className="col-span-full">
                    <FloatingField name="androidId" label="Android ID" style={STYLES.DEFAULT} />
                  </div>
                  <div className="col-span-full">
                    <FloatingField name="simPhoneNumber" label="Phone Number" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full">
                    <FloatingField name="imei" label="IMEI" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full">
                    <FloatingField name="imei1" label="IMEI 1" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full">
                    <FloatingField name="wifiSSID" label="Wifi SSID" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full">
                    <FloatingField name="simOperatorNumeric" label="Sim Code" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full">
                    <FloatingField name="iccid" label="ICCID" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full">
                    <FloatingField name="imsi" label="IMSI" style={STYLES.DEFAULT} />
                  </div>

                  <div className="col-span-full grid grid-cols-1 gap-4 sm:grid-cols-2">
                    <FloatingField name="latitude" label="Latitude" style={STYLES.DEFAULT} />

                    <FloatingField name="longitude" label="Longitude" style={STYLES.DEFAULT} />
                  </div>
                </div>
              </div>
            </div>
          </div>
        </Form>
      </div>
    </Modal>
  )
}
