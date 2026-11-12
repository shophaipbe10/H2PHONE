'use client'

import { useState } from 'react'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import HiddenFormField from '@/components/FloatingField/components/HiddenFormField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { BaseProvider, ProviderApiKey, ProviderConfig, ProviderConfigTabKey } from '@/types/providerConfig.type'
import { DeleteOutlined, DownOutlined, HolderOutlined, PlusOutlined, SettingOutlined } from '@ant-design/icons'
import { Button, Card, Divider, Form, Switch, Tooltip, message } from 'antd'
import { createProviderApiKey, createProviderByType } from '../../providerConfig.factory'
import { ConfigSection, GmailProviderFields, PhoneProviderFields, ProviderGetMeFields, ProxyProviderFields } from './ProviderTypeFields'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import { useGetDevicesQuery } from '@/services/devices.service'
import { getDeviceKey } from '@/utils/device'
import { reorderProviders as reorderProviderPriorities } from './reorderProviders'

type Props = {
  title: string
  description: string
  type: ProviderConfigTabKey
  onReorder: (type: ProviderConfigTabKey) => void
}

type ProviderFieldsProps = {
  type: ProviderConfigTabKey
  fieldName: number
  index: number
  onRemove: () => void
  onDragStart: (event: React.DragEvent<HTMLButtonElement>) => void
  onDragEnd: () => void
  onMove: (direction: -1 | 1) => void
}

type RemoveListItem = (index: number | number[]) => void

export default function ProviderList({ title, description, type, onReorder }: Props) {
  const form = Form.useFormInstance<ProviderConfig>()
  const [draggedIndex, setDraggedIndex] = useState<number | null>(null)
  const [dropIndex, setDropIndex] = useState<number | null>(null)
  const handleRemoveProvider = (fieldName: number, remove: RemoveListItem) => {
    remove(fieldName)
  }
  const clearDrag = () => {
    setDraggedIndex(null)
    setDropIndex(null)
  }
  const reorderProviders = (from: number, to: number, move: (from: number, to: number) => void) => {
    const providers = form.getFieldValue([type, 'providers']) as ProviderConfig[typeof type]['providers'] | undefined
    if (!providers || from === to || from < 0 || to < 0 || from >= providers.length || to >= providers.length) return
    const reordered = reorderProviderPriorities(providers as BaseProvider[], from, to)
    move(from, to)
    form.setFieldValue([type, 'providers'], reordered)
    onReorder(type)
  }

  return (
    <Card className="!rounded-2xl !border-[#AAD6FF] !bg-[var(--bg-card)] !shadow-[0px_4px_4px_0px_#ACC9FF99] [&_.ant-card-body]:!p-6">
      <Form.List name={[type, 'providers']}>
        {(fields, { add, remove, move }) => (
          <div className="flex flex-col gap-6">
            <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">{title}</h3>

                <div className="mt-2 text-sm text-[var(--text-tertiary)]">{description}</div>
              </div>

              <ActionButton
                htmlType="button"
                icon={<PlusOutlined />}
                onClick={() => {
                  const providers = form.getFieldValue([type, 'providers']) as ProviderConfig[typeof type]['providers'] | undefined
                  const nextPriority = Math.max(0, ...(providers ?? []).map((provider) => provider.priority ?? 0)) + 1
                  add({ ...createProviderByType(type, fields.length), priority: nextPriority })
                }}
              >
                Thêm provider
              </ActionButton>
            </div>

            {fields.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-[var(--border-default)] p-8 text-center text-sm text-[var(--text-tertiary)]">
                Chưa có provider nào được cấu hình
              </div>
            ) : (
              <div className="flex flex-col gap-5">
                {fields.map((field, index) => (
                  <div
                    key={field.key}
                    className={dropIndex === index && draggedIndex !== index ? 'rounded-2xl ring-2 ring-blue-500 ring-offset-2' : ''}
                    onDragOver={(event) => {
                      if (draggedIndex === null) return
                      event.preventDefault()
                      setDropIndex(index)
                    }}
                    onDrop={(event) => {
                      event.preventDefault()
                      if (draggedIndex !== null) reorderProviders(draggedIndex, index, move)
                      clearDrag()
                    }}
                  >
                    <ProviderFields
                      type={type}
                      fieldName={field.name}
                      index={index}
                      onRemove={() => handleRemoveProvider(field.name, remove)}
                      onDragStart={(event) => {
                        event.dataTransfer.effectAllowed = 'move'
                        event.dataTransfer.setData('text/plain', String(index))
                        setDraggedIndex(index)
                      }}
                      onDragEnd={clearDrag}
                      onMove={(direction) => reorderProviders(index, index + direction, move)}
                    />
                  </div>
                ))}
              </div>
            )}
          </div>
        )}
      </Form.List>
    </Card>
  )
}

function ProviderFields({ type, fieldName, index, onRemove, onDragStart, onDragEnd, onMove }: ProviderFieldsProps) {
  const form = Form.useFormInstance<ProviderConfig>()
  const { confirmDelete } = useDeleteConfirmAction()
  const [expanded, setExpanded] = useState(false)

  const providerName = Form.useWatch([type, 'providers', fieldName, 'name'], form)
  const providerEnabled = Form.useWatch([type, 'providers', fieldName, 'enabled'], form)
  const providerPriority = Form.useWatch([type, 'providers', fieldName, 'priority'], form)

  return (
    <>
      <div className="rounded-2xl border border-[#AAD6FF] bg-[var(--bg-card)] p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <HiddenFormField name={[fieldName, 'id']} />

        <div className="flex flex-col gap-5">
          <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
            <div className="flex min-w-0 items-center gap-2">
            <button
              type="button"
              draggable
              onDragStart={onDragStart}
              onDragEnd={onDragEnd}
              onKeyDown={(event) => {
                if (event.key !== 'ArrowUp' && event.key !== 'ArrowDown') return
                event.preventDefault()
                onMove(event.key === 'ArrowUp' ? -1 : 1)
              }}
              aria-label={`Kéo sắp xếp ${providerName || `${type.toUpperCase()} Provider ${index + 1}`}; dùng phím lên hoặc xuống`}
              title="Kéo để sắp xếp ưu tiên"
              className="flex h-8 w-8 shrink-0 cursor-grab items-center justify-center rounded-lg text-slate-500 hover:bg-blue-50 hover:text-blue-600 active:cursor-grabbing"
            >
              <HolderOutlined />
            </button>
            <button
              type="button"
              aria-expanded={expanded}
              onClick={() => setExpanded((current) => !current)}
              className="flex min-w-0 items-center gap-3 text-left"
            >
              <Badge tone={providerEnabled ? 'success' : 'default'}>{providerEnabled ? 'Đang bật' : 'Đã tắt'}</Badge>
              <Badge tone="blue">Ưu tiên: {providerPriority ?? 0}</Badge>

              <span className="min-w-0 truncate font-semibold text-[var(--text-primary)]">
                {providerName || `${type.toUpperCase()} Provider ${index + 1}`}
              </span>
              <DownOutlined
                className={`shrink-0 text-xs text-[var(--theme-primary)] transition-transform ${expanded ? 'rotate-180' : ''}`}
              />
            </button>
            </div>

            <div className="flex items-center gap-2">
              <Form.Item name={[fieldName, 'enabled']} valuePropName="checked" className="!mb-0">
                <Switch />
              </Form.Item>

              <Button
                danger
                htmlType="button"
                icon={<DeleteOutlined />}
                aria-label="Xoá provider"
                className="!inline-flex !h-8 !w-8 !min-w-8 !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0 [&_.ant-btn-icon]:!inline-flex [&_.ant-btn-icon]:!items-center [&_.ant-btn-icon]:!justify-center [&_.ant-btn-icon]:!leading-none"
                onClick={() =>
                  confirmDelete({
                    title: 'Xoá provider?',
                    description: (
                      <>
                        Provider <strong>“{providerName || `${type.toUpperCase()} Provider ${index + 1}`}”</strong> sẽ bị xoá khỏi cấu hình.
                      </>
                    ),
                    confirmText: 'Xoá provider',
                    onConfirm: onRemove,
                  })
                }
              />
            </div>
          </div>

          {expanded && (
            <div className="flex flex-col gap-4">
              <ConfigSection title="Thông tin provider">
                <div className={`grid grid-cols-1 gap-4 md:grid-cols-2 ${type === 'proxy' ? 'xl:grid-cols-3' : 'xl:grid-cols-4'}`}>
                  <FloatingField
                    name={[fieldName, 'name']}
                    watchName={[type, 'providers', fieldName, 'name']}
                    label="Tên provider"
                    required
                    style={STYLES.DEFAULT}
                  />
                  <FloatingField
                    name={[fieldName, 'baseUrl']}
                    watchName={[type, 'providers', fieldName, 'baseUrl']}
                    label="Base URL"
                    style={STYLES.DEFAULT}
                  />

                  {type !== 'proxy' && (
                    <FloatingField
                      name={[fieldName, 'serviceCode']}
                      watchName={[type, 'providers', fieldName, 'serviceCode']}
                      label="Service code"
                      style={STYLES.DEFAULT}
                    />
                  )}

                  <FloatingField
                    name={[fieldName, 'priority']}
                    label="Priority"
                    type="number"
                    required
                    style={STYLES.DEFAULT}
                    config={{ number: { min: 0 } }}
                    watchName={[type, 'providers', fieldName, 'priority']}
                  />
                </div>
              </ConfigSection>

              {type === 'proxy' ? (
                <ProviderApiKeys type={type} fieldName={fieldName} />
              ) : (
                <SingleProviderApiKey type={type} fieldName={fieldName} />
              )}

              {type === 'proxy' && <ProxyProviderFields fieldName={fieldName} />}

              {type === 'gmail' && <GmailProviderFields fieldName={fieldName} />}

              {type === 'phone' && <PhoneProviderFields fieldName={fieldName} />}

              <ProviderGetMeFields providerType={type} fieldName={fieldName} />

              <ConfigSection title="Điều kiện chuyển provider">
                <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
                  <Form.Item
                    name={[fieldName, 'switchProviderWhenFailed']}
                    label={<Label text="Đổi provider khi hết số lần retry" />}
                    valuePropName="checked"
                  >
                    <Switch />
                  </Form.Item>
                </div>
              </ConfigSection>
            </div>
          )}

          {expanded && <Divider className="!m-0" />}

          {expanded && (
            <div className="flex items-center gap-2 text-sm text-[var(--text-tertiary)]">
              <SettingOutlined />
              <span className="flex flex-wrap gap-x-1">
                <span>Có thể dùng biến trong URL:</span>
                {(type === 'proxy' ? ['baseUrl', 'apiKey', 'deviceId'] : ['baseUrl', 'apiKey', 'serviceCode', 'deviceId', 'requestId', 'account', 'otp']).map((name, index, names) => (
                  <Tooltip key={name} title="Nhấn để sao chép" rootClassName="provider-variable-tooltip">
                    <button
                      type="button"
                      className="cursor-pointer text-[var(--theme-primary)] hover:underline"
                      aria-label={`Sao chép {{${name}}}`}
                      onClick={async () => {
                        try {
                          await navigator.clipboard.writeText(`{{${name}}}`)
                          message.success(`Đã sao chép {{${name}}}`)
                        } catch {
                          message.error('Không thể sao chép biến')
                        }
                      }}
                    >
                      {`{{${name}}}${index < names.length - 1 ? ',' : '.'}`}
                    </button>
                  </Tooltip>
                ))}
              </span>
            </div>
          )}
        </div>
      </div>
    </>
  )
}

function ProviderApiKeys({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  const { confirmDelete } = useDeleteConfirmAction()
  const form = Form.useFormInstance<ProviderConfig>()
  const { data: devices = [], isFetching: devicesLoading } = useGetDevicesQuery()
  const apiKeys: ProviderApiKey[] = Form.useWatch([type, 'providers', fieldName, 'apiKeys'], form) ?? []
  const selectedDeviceIds = new Set(apiKeys.map((item) => item?.deviceId).filter(Boolean))
  const deviceOptions = devices
    .map((device) => getDeviceKey(device))
    .filter((deviceId): deviceId is string => Boolean(deviceId))
    .map((deviceId) => ({ label: deviceId, value: deviceId }))
  const handleRemoveKey = (keyFieldName: number, remove: RemoveListItem) => {
    remove(keyFieldName)
  }

  return (
    <>
      <ConfigSection title="API keys">
        <Form.List name={[fieldName, 'apiKeys']}>
          {(fields, { add, remove }) => (
            <div className="flex flex-col gap-4">
              {fields.map((field, index) => (
                <div
                  key={field.key}
                  className="grid grid-cols-1 gap-4 rounded-xl border border-[#AAD6FF] bg-slate-50/60 p-4 md:grid-cols-[1fr_1.4fr_1.2fr_32px] md:items-center"
                >
                  <HiddenFormField name={[field.name, 'id']} />

                  <FloatingField
                    name={[field.name, 'name']}
                    watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'name']}
                    label={`Tên key ${index + 1}`}
                    required
                    style={STYLES.DEFAULT}
                  />

                  <FloatingField
                    name={[field.name, 'apiKey']}
                    watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'apiKey']}
                    label="API Key"
                    type="password"
                    required
                    style={STYLES.DEFAULT}
                  />

                  <FloatingField
                    name={[field.name, 'deviceId']}
                    watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'deviceId']}
                    label="Thiết bị"
                    type="select"
                    required
                    options={deviceOptions.filter(
                      (option) => option.value === apiKeys[field.name]?.deviceId || !selectedDeviceIds.has(option.value),
                    )}
                    style={STYLES.DEFAULT}
                    config={{ loading: devicesLoading, select: { showSearch: true } }}
                  />

                  <Button
                    danger
                    htmlType="button"
                    icon={<DeleteOutlined />}
                    className="!inline-flex !h-8 !w-8 !min-w-8 !self-center !justify-self-center !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0 [&_.ant-btn-icon]:!inline-flex [&_.ant-btn-icon]:!h-full [&_.ant-btn-icon]:!items-center [&_.ant-btn-icon]:!justify-center [&_.ant-btn-icon]:!leading-none [&_.anticon]:!inline-flex [&_.anticon]:!items-center [&_.anticon]:!justify-center [&_svg]:!block"
                    disabled={fields.length === 1}
                    onClick={() =>
                      confirmDelete({
                        title: 'Xoá API key?',
                        description: `API key ${index + 1} sẽ bị xoá khỏi provider này.`,
                        confirmText: 'Xoá API key',
                        onConfirm: () => handleRemoveKey(field.name, remove),
                      })
                    }
                  />
                </div>
              ))}

              <ActionButton
                htmlType="button"
                variant="secondary"
                icon={<PlusOutlined />}
                onClick={() => add(createProviderApiKey(`Key ${fields.length + 1}`))}
              >
                Thêm key
              </ActionButton>
            </div>
          )}
        </Form.List>
      </ConfigSection>
    </>
  )
}

function SingleProviderApiKey({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  return (
    <ConfigSection title="API key">
      <FloatingField
        name={[fieldName, 'apiKey']}
        watchName={[type, 'providers', fieldName, 'apiKey']}
        label="API Key"
        type="password"
        required
        style={STYLES.DEFAULT}
      />
    </ConfigSection>
  )
}

function Label({ text }: { text: string }) {
  return <span className="font-semibold text-[var(--text-primary)]">{text}</span>
}
