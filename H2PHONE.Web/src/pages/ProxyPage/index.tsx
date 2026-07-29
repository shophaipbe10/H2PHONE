import Badge from '@/components/Badge'
import GradientButton from '@/components/GradientButton'
import {
  useDeleteProxyDeviceConfigMutation,
  useGetProxyDeviceConfigsQuery,
  useSaveProxyDeviceConfigMutation,
} from '@/services/proxy.service'
import { useGetProviderConfigQuery } from '@/services/providerConfig.service'
import { useGetDevicesQuery } from '@/services/devices.service'
import { getDeviceKey } from '@/pages/DevicePage/helper'
import type { ProxyDeviceConfigsState } from '@/types/proxy.type'
import { CloudServerOutlined, SaveOutlined } from '@ant-design/icons'
import { Form, Skeleton, message } from 'antd'
import { useEffect, useMemo } from 'react'
import ProxyDeviceConfigs from './_components/ProxyDeviceConfigs'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'

export default function ProxyPage() {
  const [form] = Form.useForm<ProxyDeviceConfigsState>()
  const {
    data: providerConfig,
    isFetching: isFetchingProviderConfig,
    isError: isProviderConfigError,
    error: providerConfigError,
  } = useGetProviderConfigQuery()
  const {
    data: devices = [],
    isFetching: isFetchingDevices,
    isError: isDevicesError,
    error: devicesError,
  } = useGetDevicesQuery()
  const {
    data: proxyDeviceConfigs = [],
    isFetching: isFetchingDeviceConfigs,
    isError: isDeviceConfigsError,
    error: deviceConfigsError,
  } = useGetProxyDeviceConfigsQuery()
  const [saveProxyDeviceConfig, { isLoading: isSaving }] = useSaveProxyDeviceConfigMutation()
  const [deleteProxyDeviceConfig] = useDeleteProxyDeviceConfigMutation()
  const deviceConfigs = Form.useWatch('deviceConfigs', form) ?? []
  const isFetching = isFetchingProviderConfig || isFetchingDeviceConfigs
  const deviceOptions = useMemo(
    () =>
      devices
        .map((device) => getDeviceKey(device))
        .filter((deviceId): deviceId is string => Boolean(deviceId))
        .map((deviceId) => ({ label: deviceId, value: deviceId })),
    [devices],
  )

  useEffect(() => {
    form.setFieldsValue({ deviceConfigs: proxyDeviceConfigs })
  }, [form, proxyDeviceConfigs])

  useEffect(() => {
    if (isProviderConfigError) notiError(providerConfigError, 'Không tải được danh sách provider')
  }, [providerConfigError, isProviderConfigError])

  useEffect(() => {
    if (isDeviceConfigsError) notiError(deviceConfigsError, 'Không tải được cấu hình proxy theo máy')
  }, [deviceConfigsError, isDeviceConfigsError])

  useEffect(() => {
    if (isDevicesError) notiError(devicesError, 'Không tải được danh sách thiết bị')
  }, [devicesError, isDevicesError])

  const handleSave = async () => {
    try {
      const values = await form.validateFields()
      await Promise.all(values.deviceConfigs.map((item) => saveProxyDeviceConfig(item).unwrap()))
      message.success('Đã lưu cấu hình proxy theo máy')
    } catch (error: any) {
      if (isFormValidateError(error)) {
        scrollToFirstError({ error, form })
        return
      }

      notiError(error)
    }
  }

  const handleDelete = async (configId?: string) => {
    if (!configId) return true

    try {
      await deleteProxyDeviceConfig(configId).unwrap()
      message.success('Đã xoá cấu hình proxy của thiết bị')
      return true
    } catch (deleteError) {
      notiError(deleteError, 'Xoá cấu hình proxy thất bại')
      return false
    }
  }

  return (
    <Form<ProxyDeviceConfigsState> form={form} layout="vertical" initialValues={{ deviceConfigs: [] }}>
      <div className="proxy-page flex flex-col gap-5">
        <header className="rounded-3xl border border-[#AAD6FF] bg-[linear-gradient(135deg,var(--theme-gradient-from),var(--theme-gradient-to)),white] p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div className="flex items-center gap-3">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[linear-gradient(135deg,var(--theme-primary),var(--theme-accent))] text-lg text-white">
                <CloudServerOutlined />
              </div>
              <div>
                <h2 className="m-0 text-xl font-bold text-[var(--text-primary)]">Proxy theo thiết bị</h2>
                <div className="mt-1 text-sm text-[var(--text-tertiary)]">Gán provider và API key proxy riêng cho từng thiết bị.</div>
              </div>
            </div>

            <div className="flex items-center gap-3">
              <Badge tone="blue">{deviceConfigs.length} cấu hình</Badge>
              <GradientButton onClick={handleSave} icon={<SaveOutlined />} loading={isSaving} disabled={isFetching}>
                Lưu cấu hình
              </GradientButton>
            </div>
          </div>
        </header>

        {isFetching && (!providerConfig || isFetchingDeviceConfigs) ? (
          <Skeleton active />
        ) : (
          <ProxyDeviceConfigs
            providers={providerConfig?.proxy.providers ?? []}
            deviceOptions={deviceOptions}
            devicesLoading={isFetchingDevices}
            onDelete={handleDelete}
          />
        )}
      </div>
    </Form>
  )
}
