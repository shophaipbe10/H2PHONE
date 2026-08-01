import Badge from '@/components/Badge'
import ActionButton from '@/components/ActionButton'
import PageSectionHeader from '@/components/PageSectionHeader'
import {
  useDeleteProxyDeviceConfigMutation,
  useGetProxyDeviceConfigsQuery,
  useSaveProxyDeviceConfigMutation,
} from '@/services/proxy.service'
import { useGetProviderConfigQuery } from '@/services/providerConfig.service'
import { useGetDevicesQuery } from '@/services/devices.service'
import { getDeviceKey } from '@/utils/device'
import type { ProxyDeviceConfigsState } from '@/types/proxy.type'
import { CloudServerOutlined, SaveOutlined } from '@ant-design/icons'
import { Form, message } from 'antd'
import { useCallback, useMemo } from 'react'
import ProxyDeviceConfigs from './_components/ProxyDeviceConfigs'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import { useDeferredRenderValue } from '@/hooks/useDeferredRenderValue'
import PageSkeleton from '@/components/PageSkeleton'
import { isDeepEqual } from '@/utils/isDeepEqual'

export default function ProxyPage() {
  const [form] = Form.useForm<ProxyDeviceConfigsState>()
  const { data: providerConfig, isFetching: isFetchingProviderConfig } = useGetProviderConfigQuery()
  const { data: devices = [], isFetching: isFetchingDevices } = useGetDevicesQuery()
  const { data: proxyDeviceConfigs, isFetching: isFetchingDeviceConfigs } = useGetProxyDeviceConfigsQuery()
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

  const prepareProxyDeviceConfigs = useCallback(
    (configs: ProxyDeviceConfigsState['deviceConfigs']) => {
      if (!isDeepEqual(form.getFieldValue('deviceConfigs'), configs)) {
        form.setFieldsValue({ deviceConfigs: configs })
      }
    },
    [form],
  )
  const preparedProxyDeviceConfigs = useDeferredRenderValue(proxyDeviceConfigs, prepareProxyDeviceConfigs)
  const formReady = Boolean(preparedProxyDeviceConfigs)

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
        <PageSectionHeader
          icon={<CloudServerOutlined />}
          title="Proxy theo thiết bị"
          description="Gán provider và API key proxy riêng cho từng thiết bị."
          actions={
            <>
              <Badge tone="blue">{deviceConfigs.length} cấu hình</Badge>
              <ActionButton onClick={handleSave} icon={<SaveOutlined />} loading={isSaving} disabled={isFetching}>
                Lưu cấu hình
              </ActionButton>
            </>
          }
        />

        {!formReady || (isFetching && (!providerConfig || isFetchingDeviceConfigs)) ? (
          <PageSkeleton />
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
