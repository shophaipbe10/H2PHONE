import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import HiddenFormField from '@/components/FloatingField/components/HiddenFormField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { ProxyProvider } from '@/types/providerConfig.type'
import type { ProxyDeviceConfigsState } from '@/types/proxy.type'
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import { Button, Empty, Form, Switch } from 'antd'
import { createProxyDeviceConfig } from '../../proxy.factory'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import { useMemo } from 'react'

type ProviderOption = { label: string; value: string }

export default function ProxyDeviceConfigs({
  providers,
  deviceOptions,
  devicesLoading,
  onDelete,
}: {
  providers: ProxyProvider[]
  deviceOptions: ProviderOption[]
  devicesLoading: boolean
  onDelete: (configId?: string) => Promise<boolean>
}) {
  const form = Form.useFormInstance<ProxyDeviceConfigsState>()
  const { confirmDelete } = useDeleteConfirmAction()
  const deviceConfigs = Form.useWatch('deviceConfigs', form) ?? []
  const selectedDeviceIds = useMemo(
    () => new Set(deviceConfigs.map((config) => config?.deviceId).filter((deviceId): deviceId is string => Boolean(deviceId))),
    [deviceConfigs],
  )
  const availableProviders = useMemo(
    () => providers.filter((provider) => provider.id && provider.apiKeys?.some((item) => item.id)),
    [providers],
  )
  const providerOptions: ProviderOption[] = useMemo(
    () => availableProviders.map((provider) => ({ label: provider.name?.trim() || provider.id!, value: provider.id! })),
    [availableProviders],
  )

  return (
    <>
      <section className="flex flex-col gap-6 rounded-2xl border border-[#AAD6FF] bg-white p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <Form.List name="deviceConfigs">
          {(fields, { add, remove }) => (
            <div className="flex flex-col gap-6">
              <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
                <div>
                  <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">Cấu hình proxy theo máy</h3>
                  <div className="mt-2 text-sm text-[var(--text-tertiary)]">
                    Chọn provider và API key cho từng thiết bị. Proxy cố định sẽ được ưu tiên khi có giá trị.
                  </div>
                </div>

                <ActionButton
                  htmlType="button"
                  icon={<PlusOutlined />}
                  disabled={availableProviders.length === 0}
                  title={availableProviders.length === 0 ? 'Hãy cấu hình provider và API key tại page Cấu hình trước' : undefined}
                  onClick={() => {
                    const provider = availableProviders[0]
                    const providerId = provider?.id
                    const providerApiKeyId = provider?.apiKeys?.[0]?.id

                    if (providerId && providerApiKeyId) add(createProxyDeviceConfig(providerId, providerApiKeyId))
                  }}
                >
                  Thêm máy
                </ActionButton>
              </div>

              {fields.length === 0 ? (
                <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có cấu hình proxy theo máy" />
              ) : (
                <div className="flex flex-col gap-4">
                  {fields.map((field, index) => (
                    <div
                      key={field.key}
                      className="grid grid-cols-1 gap-4 rounded-2xl border border-[#AAD6FF] bg-slate-50/60 p-4 md:grid-cols-2 xl:grid-cols-[64px_1fr_1fr_1fr_1.4fr_1fr_80px_32px] xl:items-center"
                    >
                      <HiddenFormField name={[field.name, 'id']} />

                      <div className="flex items-center justify-start md:col-span-2 xl:col-span-1 xl:justify-center">
                        <Badge tone="processing">#{index + 1}</Badge>
                      </div>

                      <FloatingField
                        name={[field.name, 'deviceId']}
                        watchName={['deviceConfigs', field.name, 'deviceId']}
                        label="Mã thiết bị / Số sê-ri"
                        type="select"
                        required
                        options={deviceOptions.filter(
                          (option) => option.value === deviceConfigs[field.name]?.deviceId || !selectedDeviceIds.has(option.value),
                        )}
                        style={STYLES.DEFAULT}
                        config={{ loading: devicesLoading, select: { showSearch: true } }}
                      />

                      <ProxyProviderKeyFields fieldName={field.name} providers={providers} providerOptions={providerOptions} />

                      <FloatingField
                        name={[field.name, 'proxy']}
                        watchName={['deviceConfigs', field.name, 'proxy']}
                        label="Proxy cố định"
                        style={STYLES.DEFAULT}
                      />

                      <FloatingField
                        name={[field.name, 'note']}
                        watchName={['deviceConfigs', field.name, 'note']}
                        label="Ghi chú"
                        style={STYLES.DEFAULT}
                      />

                      <div className="flex items-center justify-between gap-4 md:col-span-2 xl:col-span-2 xl:justify-center xl:gap-6">
                        <Form.Item name={[field.name, 'enabled']} valuePropName="checked" className="!mb-0">
                          <Switch />
                        </Form.Item>

                        <Button
                          danger
                          htmlType="button"
                          icon={<DeleteOutlined />}
                          aria-label={`Xoá cấu hình proxy ${index + 1}`}
                          className="!inline-flex !h-8 !w-8 !min-w-8 !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0 [&_.ant-btn-icon]:!inline-flex [&_.ant-btn-icon]:!items-center [&_.ant-btn-icon]:!justify-center [&_.ant-btn-icon]:!leading-none"
                          onClick={() => {
                            const configId = form.getFieldValue(['deviceConfigs', field.name, 'id']) as string | undefined
                            confirmDelete({
                              title: 'Xoá cấu hình proxy?',
                              description: `Cấu hình proxy của thiết bị #${index + 1} sẽ bị xoá.`,
                              confirmText: 'Xoá cấu hình',
                              onConfirm: async () => {
                                if (await onDelete(configId)) {
                                  remove(field.name)
                                  return true
                                }
                                return false
                              },
                            })
                          }}
                        />
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
        </Form.List>
      </section>
    </>
  )
}

function ProxyProviderKeyFields({
  fieldName,
  providers,
  providerOptions,
}: {
  fieldName: number
  providers: ProxyProvider[]
  providerOptions: ProviderOption[]
}) {
  const form = Form.useFormInstance<ProxyDeviceConfigsState>()
  const providerId = Form.useWatch(['deviceConfigs', fieldName, 'providerId'], form) as string | undefined
  const selectedProvider = providers.find((provider) => provider.id === providerId)
  const keyOptions: ProviderOption[] = (selectedProvider?.apiKeys || []).map((item) => ({ label: item.name, value: item.id }))

  return (
    <>
      <FloatingField
        name={[fieldName, 'providerId']}
        watchName={['deviceConfigs', fieldName, 'providerId']}
        label="Provider"
        type="select"
        required
        options={providerOptions}
        onChange={(value?: string) => {
          const nextProvider = providers.find((provider) => provider.id === value)
          form.setFieldValue(['deviceConfigs', fieldName, 'providerApiKeyId'], nextProvider?.apiKeys?.[0]?.id)
        }}
        style={STYLES.DEFAULT}
        config={{ select: { showSearch: true } }}
      />

      <FloatingField
        name={[fieldName, 'providerApiKeyId']}
        watchName={['deviceConfigs', fieldName, 'providerApiKeyId']}
        label="Tên key"
        type="select"
        required
        disabled={!providerId}
        options={keyOptions}
        style={STYLES.DEFAULT}
        config={{ select: { showSearch: true } }}
      />
    </>
  )
}
