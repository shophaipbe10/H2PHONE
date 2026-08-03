import { CloseOutlined, ExperimentOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { Form, Modal, message } from 'antd'
import { useEffect, useMemo, useRef } from 'react'
import type { DeviceConfigModel, DeviceModel, DeviceModelWithRealtime, RandomFormValues } from '@/types/devices.types'
import type { CarrierOption, CountryOption } from '@/types/countryOption.type'
import { useChangeDeviceInfoMutation, useRandomDeviceInfoMutation } from '@/services/devices.service'
import { getActionStatusColor, getActionStatusText, getDeviceKey } from '../../helper'
import Badge from '@/components/Badge'
import ActionButton from '@/components/ActionButton'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { notiError } from '@/utils/notiError'
import { buildChangedDeviceInfo, buildRandomOptionsPayload, getInitialRandomFormValues, mergeRandomInfoIntoForm } from './helper'
import RandomFormSections, { DEVICE_RANDOM_TITLE_CLASS } from './RandomFormSections'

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

  const countryOptions = useMemo(() => {
    return countries.map((item) => ({
      label: item.countryName,
      value: item.countryCode,
    }))
  }, [countries])

  const carrierOptions = useMemo(() => {
    return carriers.map((item) => ({
      label: `${item.name}-${item.mnc}`,
      value: `${item.name}|${item.mnc}`,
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

    if (optionLoading) return
    if (!selectedDevice || !selectedDeviceId) return
    if (initializedDeviceIdRef.current === selectedDeviceId) return

    const firstCountry = countries[0]
    const initialCountryCode = selectedDevice.countryCode || savedConfig?.countryCode || firstCountry?.countryCode

    initializedDeviceIdRef.current = selectedDeviceId
    lastCountryCodeRef.current = initialCountryCode

    form.resetFields()

    form.setFieldsValue(getInitialRandomFormValues(selectedDevice, savedConfig, initialCountryCode))

    if (initialCountryCode) {
      onCountryChange(initialCountryCode)
    }
  }, [open, optionLoading, selectedDeviceId, selectedDevice, countries, savedConfig, form, onCountryChange])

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
      const payload = buildRandomOptionsPayload(values, countries, carriers)

      const info = await randomDeviceInfo({
        deviceId,
        body: payload,
      }).unwrap()

      onRandomInfoChange(info)

      form.setFieldsValue(mergeRandomInfoIntoForm(values, info))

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
      const options = buildRandomOptionsPayload(values, countries, carriers)
      const tempInfo = buildChangedDeviceInfo(randomInfo, values, deviceId)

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
              <h3 className={`m-0 truncate text-lg font-bold ${DEVICE_RANDOM_TITLE_CLASS}`}>Tạo và thay đổi thông tin thiết bị</h3>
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
        <ActionButton variant="danger" onClick={handleClose} disabled={randomLoading || changeLoading}>
          Đóng
        </ActionButton>

        <ActionButton
          variant="warning"
          icon={<ThunderboltOutlined />}
          loading={randomLoading}
          disabled={changeLoading}
          onClick={handleRandom}
        >
          Tạo thông tin
        </ActionButton>

        <ActionButton
          variant="primary"
          icon={<ExperimentOutlined />}
          loading={changeLoading}
          disabled={!randomInfo || randomLoading}
          onClick={handleChange}
        >
          Thay đổi thiết bị
        </ActionButton>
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
          <RandomFormSections
            countryOptions={countryOptions}
            carrierOptions={carrierOptions}
            optionLoading={optionLoading}
            isFakeSim={isFakeSim}
            isUseManualWifiName={isUseManualWifiName}
            randomInfo={randomInfo}
          />
        </Form>
      </div>
    </Modal>
  )
}
