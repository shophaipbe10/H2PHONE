'use client'

import { useState } from 'react'
import { DragDropProvider } from '@dnd-kit/react'
import { isSortable, useSortable } from '@dnd-kit/react/sortable'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import HiddenFormField from '@/components/FloatingField/components/HiddenFormField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { BaseProvider, ProviderApiKey, ProviderConfig, ProviderConfigTabKey } from '@/types/providerConfig.type'
import {
  CloseOutlined,
  DeleteOutlined,
  DownOutlined,
  HolderOutlined,
  ImportOutlined,
  PlusOutlined,
  SettingOutlined,
} from '@ant-design/icons'
import { Button, Card, Divider, Form, Input, Modal, Switch, Tooltip, message } from 'antd'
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
  providerName?: string
  providerEnabled?: boolean
  onRemove: () => void
  onMove: (direction: -1 | 1) => void
  handleRef: React.Ref<HTMLButtonElement>
}

type RemoveListItem = (index: number | number[]) => void

export default function ProviderList({ title, description, type, onReorder }: Props) {
  const form = Form.useFormInstance<ProviderConfig>()
  const handleRemoveProvider = (fieldName: number, remove: RemoveListItem) => {
    remove(fieldName)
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
                Thêm nhà cung cấp
              </ActionButton>
            </div>

            {fields.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-[var(--border-default)] p-8 text-center text-sm text-[var(--text-tertiary)]">
                Chưa có nhà cung cấp nào được cấu hình
              </div>
            ) : (
              <DragDropProvider
                onDragEnd={(event) => {
                  if (event.canceled) return
                  const { source } = event.operation
                  if (isSortable(source)) reorderProviders(source.initialIndex, source.index, move)
                }}
              >
                <div className="flex flex-col gap-5">
                  {fields.map((field, index) => (
                    <SortableProviderCard key={field.key} id={`${type}-${field.key}`} index={index} type={type}>
                      {(handleRef) => (
                        <ProviderFields
                          type={type}
                          fieldName={field.name}
                          index={index}
                          providerName={form.getFieldValue([type, 'providers', field.name, 'name'])}
                          providerEnabled={form.getFieldValue([type, 'providers', field.name, 'enabled'])}
                          onRemove={() => handleRemoveProvider(field.name, remove)}
                          onMove={(direction) => reorderProviders(index, index + direction, move)}
                          handleRef={handleRef}
                        />
                      )}
                    </SortableProviderCard>
                  ))}
                </div>
              </DragDropProvider>
            )}
          </div>
        )}
      </Form.List>
    </Card>
  )
}

function SortableProviderCard({
  id,
  index,
  type,
  children,
}: {
  id: string
  index: number
  type: ProviderConfigTabKey
  children: (handleRef: React.Ref<HTMLButtonElement>) => React.ReactNode
}) {
  const { ref, handleRef, isDragging, isDropTarget } = useSortable({ id, index, group: type })
  return (
    <div
      ref={ref}
      className={`${isDragging ? 'relative z-10 opacity-90' : ''} ${isDropTarget ? 'rounded-2xl ring-2 ring-blue-500 ring-offset-2' : ''}`}
    >
      {children(handleRef as React.Ref<HTMLButtonElement>)}
    </div>
  )
}

function ProviderFields({ type, fieldName, index, providerName, providerEnabled, onRemove, onMove, handleRef }: ProviderFieldsProps) {
  const form = Form.useFormInstance<ProviderConfig>()
  const proxyFormat = Form.useWatch(['proxy', 'providers', fieldName, 'proxyFormat'], form)
  const { confirmDelete } = useDeleteConfirmAction()
  const [expanded, setExpanded] = useState(false)

  return (
    <>
      <div className="rounded-2xl border border-[#AAD6FF] bg-[var(--bg-card)] p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <HiddenFormField name={[fieldName, 'id']} />

        <div className="flex flex-col gap-5">
          <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
            <div className="flex min-w-0 items-center gap-2">
              <button
                type="button"
                ref={handleRef}
                onKeyDown={(event) => {
                  if (event.key !== 'ArrowUp' && event.key !== 'ArrowDown') return
                  event.preventDefault()
                  onMove(event.key === 'ArrowUp' ? -1 : 1)
                }}
                aria-label={`Kéo sắp xếp ${providerName || `Nhà cung cấp ${index + 1}`}; dùng phím lên hoặc xuống`}
                title="Kéo cả thẻ để sắp xếp vị trí"
                className="flex h-8 w-8 shrink-0 touch-none cursor-grab items-center justify-center rounded-lg text-slate-500 hover:bg-blue-50 hover:text-blue-600 active:cursor-grabbing"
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

                <Form.Item noStyle shouldUpdate>
                  {({ getFieldValue }) => (
                    <span className="min-w-0 truncate font-semibold text-[var(--text-primary)]">
                      {getFieldValue([type, 'providers', fieldName, 'name']) ||
                        providerName ||
                        `Nhà cung cấp ${index + 1}`}
                    </span>
                  )}
                </Form.Item>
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
                aria-label="Xoá nhà cung cấp"
                className="!inline-flex !h-8 !w-8 !min-w-8 !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0 [&_.ant-btn-icon]:!inline-flex [&_.ant-btn-icon]:!items-center [&_.ant-btn-icon]:!justify-center [&_.ant-btn-icon]:!leading-none"
                onClick={() =>
                  confirmDelete({
                    title: 'Xoá nhà cung cấp?',
                    description: (
                      <>
                        Nhà cung cấp <strong>“{providerName || `Nhà cung cấp ${index + 1}`}”</strong> sẽ bị xoá khỏi cấu hình.
                      </>
                    ),
                    confirmText: 'Xoá nhà cung cấp',
                    onConfirm: onRemove,
                  })
                }
              />
            </div>
          </div>

          {expanded && (
            <div className="flex flex-col gap-4">
              <ConfigSection title="Thông tin nhà cung cấp">
                <div
                  className={`grid grid-cols-1 gap-4 md:grid-cols-2 ${type === 'proxy' && proxyFormat === 'custom' ? 'xl:grid-cols-4' : 'xl:grid-cols-3'}`}
                >
                  <FloatingField
                    name={[fieldName, 'name']}
                    watchName={[type, 'providers', fieldName, 'name']}
                    label="Tên nhà cung cấp"
                    required
                    style={STYLES.DEFAULT}
                  />
                  <FloatingField
                    name={[fieldName, 'baseUrl']}
                    watchName={[type, 'providers', fieldName, 'baseUrl']}
                    label="Địa chỉ gốc (Base URL)"
                    style={STYLES.DEFAULT}
                  />

                  {type === 'proxy' && (
                    <>
                      <HiddenFormField name={[fieldName, 'proxyAuthenticationEnabled']} component={Switch} valuePropName="checked" />
                      <FloatingField
                        name={[fieldName, 'proxyFormat']}
                        watchName={['proxy', 'providers', fieldName, 'proxyFormat']}
                        label="Xác thực"
                        type="select"
                        required
                        style={STYLES.DEFAULT}
                        onChange={(value) =>
                          form.setFieldValue(['proxy', 'providers', fieldName, 'proxyAuthenticationEnabled'], value !== 'none')
                        }
                        options={[
                          { label: 'Không có', value: 'none' },
                          { label: 'host:port + user/pass cấu hình', value: 'configured_credentials' },
                          { label: 'host:port:user:pass', value: 'host:port:username:password' },
                          { label: 'user:pass@host:port', value: 'username:password@host:port' },
                          { label: 'user:pass:host:port', value: 'username:password:host:port' },
                          { label: 'Tùy chỉnh', value: 'custom' },
                        ]}
                      />
                      {proxyFormat !== 'none' && (
                        <>
                          <FloatingField
                            name={[fieldName, 'proxyBasePort']}
                            watchName={['proxy', 'providers', fieldName, 'proxyBasePort']}
                            label="Port gốc"
                            type="number"
                            required
                            style={STYLES.DEFAULT}
                            config={{ number: { min: 1024, max: 65535 } }}
                          />
                          <FloatingField
                            name={[fieldName, 'proxyBandwidthLimitMbps']}
                            watchName={['proxy', 'providers', fieldName, 'proxyBandwidthLimitMbps']}
                            label="Giới hạn tổng Mbps (0 = không giới hạn)"
                            type="number"
                            style={STYLES.DEFAULT}
                            config={{ number: { min: 0, max: 10000 } }}
                          />
                        </>
                      )}
                      {proxyFormat === 'custom' && (
                        <FloatingField
                          name={[fieldName, 'proxyCustomFormat']}
                          watchName={['proxy', 'providers', fieldName, 'proxyCustomFormat']}
                          label="Mẫu, ví dụ {host}:{port}:{username}:{password}"
                          required
                          style={STYLES.DEFAULT}
                        />
                      )}
                      {proxyFormat === 'configured_credentials' && (
                        <>
                          <FloatingField
                            name={[fieldName, 'proxyUsername']}
                            watchName={['proxy', 'providers', fieldName, 'proxyUsername']}
                            label="Tên đăng nhập proxy"
                            required
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[fieldName, 'proxyPassword']}
                            watchName={['proxy', 'providers', fieldName, 'proxyPassword']}
                            label="Mật khẩu proxy"
                            type="password"
                            required
                            style={STYLES.DEFAULT}
                          />
                        </>
                      )}
                    </>
                  )}

                  {type !== 'proxy' && (
                    <FloatingField
                      name={[fieldName, 'serviceCode']}
                      watchName={[type, 'providers', fieldName, 'serviceCode']}
                      label="Mã dịch vụ"
                      style={STYLES.DEFAULT}
                    />
                  )}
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

              <ProviderSwitchCondition type={type} fieldName={fieldName} />
            </div>
          )}

          {expanded && <Divider className="!m-0" />}

          {expanded && (
            <div className="flex items-center gap-2 text-sm text-[var(--text-tertiary)]">
              <SettingOutlined />
              <span className="flex flex-wrap gap-x-1">
                <span>Có thể dùng biến trong URL:</span>
                {(type === 'proxy'
                  ? ['baseUrl', 'apiKey', 'deviceId']
                  : ['baseUrl', 'apiKey', 'serviceCode', 'deviceId', 'requestId', 'account', 'otp']
                ).map((name, index, names) => (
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

function ProviderSwitchCondition({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  const form = Form.useFormInstance<ProviderConfig>()
  const enabled = Form.useWatch([type, 'providers', fieldName, 'switchProviderWhenFailed'], form)
  const apiLabel = type === 'proxy' ? 'API lấy proxy' : type === 'gmail' ? 'API lấy tài khoản Gmail hoặc OTP' : 'API lấy số hoặc OTP'

  return (
    <ConfigSection title="Đổi nhà cung cấp khi API lỗi đủ số lần">
      <Form.Item name={[fieldName, 'switchProviderWhenFailed']} valuePropName="checked" className="!mb-0">
        <Switch />
      </Form.Item>
      {enabled && (
        <FloatingField
          name={[fieldName, 'failedCallsBeforeSwitch']}
          watchName={[type, 'providers', fieldName, 'failedCallsBeforeSwitch']}
          label={`Số lần ${apiLabel} lỗi liên tiếp để đổi nhà cung cấp`}
          type="number"
          required
          style={STYLES.DEFAULT}
          config={{ number: { min: 1 } }}
        />
      )}
    </ConfigSection>
  )
}

function ProviderApiKeys({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  const { confirmDelete } = useDeleteConfirmAction()
  const [keyList, setKeyList] = useState('')
  const [importOpen, setImportOpen] = useState(false)
  const form = Form.useFormInstance<ProviderConfig>()
  const { data: devices = [], isFetching: devicesLoading } = useGetDevicesQuery()
  const apiKeys: ProviderApiKey[] = Form.useWatch([type, 'providers', fieldName, 'apiKeys'], form) ?? []
  const proxyBasePort: number = Form.useWatch(['proxy', 'providers', fieldName, 'proxyBasePort'], form) ?? 30000
  const proxyFormat: string = Form.useWatch(['proxy', 'providers', fieldName, 'proxyFormat'], form) ?? 'none'
  const selectedDeviceIds = new Set(apiKeys.map((item) => item?.deviceId).filter(Boolean))
  const deviceOptions = devices
    .map((device) => getDeviceKey(device))
    .filter((deviceId): deviceId is string => Boolean(deviceId))
    .map((deviceId) => ({ label: deviceId, value: deviceId }))
  const handleRemoveKey = (keyFieldName: number, remove: RemoveListItem) => {
    remove(keyFieldName)
  }
  const handleRemoveAllKeys = () => {
    form.setFieldValue(['proxy', 'providers', fieldName, 'apiKeys'], [])
    message.success('Đã xóa toàn bộ khóa API và gán máy. Nhấn Lưu cấu hình để áp dụng.')
  }
  const handleImportKeys = () => {
    const pastedKeys = keyList
      .split(/\r?\n/)
      .map((key) => key.trim())
      .filter(Boolean)
    if (!pastedKeys.length) {
      message.warning('Vui lòng nhập ít nhất một khóa API')
      return
    }

    const path: ['proxy', 'providers', number, 'apiKeys'] = ['proxy', 'providers', fieldName, 'apiKeys']
    const currentKeys: ProviderApiKey[] = form.getFieldValue(path) ?? []
    const seenKeys = new Set(currentKeys.map((key) => key.apiKey.trim()).filter(Boolean))
    const keys = pastedKeys.filter((key) => {
      if (seenKeys.has(key)) return false
      seenKeys.add(key)
      return true
    })
    const skippedCount = pastedKeys.length - keys.length
    if (skippedCount > 0) setKeyList(keys.join('\n'))
    if (!keys.length) {
      message.info(`Đã bỏ ${skippedCount} khóa API trùng. Không còn khóa mới để nhập.`)
      return
    }
    const availableDevices = deviceOptions
      .map((option) => option.value)
      .filter((deviceId) => !currentKeys.some((key) => key.deviceId === deviceId))
    if (keys.length > availableDevices.length) {
      message.warning(`Chỉ còn ${availableDevices.length} thiết bị chưa gán. Cần ${keys.length} thiết bị để nhập khóa.`)
      return
    }

    const emptyIndex = currentKeys.findIndex((key) => !key.apiKey.trim() && !key.deviceId)
    const nextKeys = [...currentKeys]
    keys.forEach((apiKey, index) => {
      const key = { ...createProviderApiKey(`Khóa ${nextKeys.length + 1}`), apiKey, deviceId: availableDevices[index] }
      if (index === 0 && emptyIndex >= 0) {
        nextKeys[emptyIndex] = { ...key, id: nextKeys[emptyIndex].id, name: nextKeys[emptyIndex].name }
      } else {
        nextKeys.push(key)
      }
    })
    form.setFieldValue(path, nextKeys)
    setKeyList('')
    setImportOpen(false)
    message.success(`Đã nhập ${keys.length} khóa API và gán thiết bị${skippedCount ? `, bỏ ${skippedCount} khóa trùng` : ''}`)
  }

  return (
    <>
      <ConfigSection title="Danh sách khóa API">
        <div className="flex flex-wrap items-center gap-3">
          {type === 'proxy' && (
            <ActionButton htmlType="button" variant="secondary" onClick={() => setImportOpen(true)}>
              Nhập khóa API
            </ActionButton>
          )}
          {type === 'proxy' && (
            <ActionButton
              htmlType="button"
              variant="danger"
              icon={<DeleteOutlined />}
              disabled={apiKeys.length === 0}
              onClick={() =>
                confirmDelete({
                  title: 'Xóa toàn bộ khóa API?',
                  description: `Xóa ${apiKeys.length} khóa API cùng các gán máy trong nhà cung cấp này. Nhấn Lưu cấu hình để áp dụng.`,
                  confirmText: 'Xóa toàn bộ',
                  onConfirm: handleRemoveAllKeys,
                })
              }
            >
              Xóa toàn bộ khóa
            </ActionButton>
          )}
        </div>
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
                    label={`Tên khóa ${index + 1}`}
                    required
                    style={STYLES.DEFAULT}
                  />

                  <FloatingField
                    name={[field.name, 'apiKey']}
                    watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'apiKey']}
                    label="Khóa API"
                    type="password"
                    required
                    style={STYLES.DEFAULT}
                  />

                  <FloatingField
                    name={[field.name, 'deviceId']}
                    watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'deviceId']}
                    label={proxyFormat === 'none' ? 'Thiết bị' : `Thiết bị · Port ${proxyBasePort + index + 1}`}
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
                        title: 'Xoá khóa API?',
                        description: `Khóa API ${index + 1} sẽ bị xoá khỏi nhà cung cấp này.`,
                        confirmText: 'Xoá khóa API',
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
                onClick={() => add(createProviderApiKey(`Khóa ${fields.length + 1}`))}
              >
                Thêm khóa
              </ActionButton>
            </div>
          )}
        </Form.List>
      </ConfigSection>
      {type === 'proxy' && (
        <Modal
          rootClassName="proxy-key-import-modal"
          open={importOpen}
          width={520}
          centered
          destroyOnClose
          closable={false}
          onCancel={() => setImportOpen(false)}
          title={
            <div className="flex items-center justify-between gap-4 border-b border-[#AAD6FF] bg-gradient-to-r from-blue-50 to-cyan-50 px-5 py-4">
              <div className="flex min-w-0 items-center gap-3">
                <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-600 to-blue-500 text-xl text-white shadow-lg shadow-blue-100">
                  <ImportOutlined />
                </div>
                <h3 className="m-0 min-w-0 text-lg font-bold text-[var(--text-primary)]">Nhập khóa API</h3>
              </div>
              <button
                type="button"
                onClick={() => setImportOpen(false)}
                aria-label="Đóng hộp nhập khóa API"
                className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-blue-100 text-blue-700 transition hover:bg-blue-200"
              >
                <CloseOutlined />
              </button>
            </div>
          }
          footer={
            <div className="flex flex-col-reverse gap-3 border-t border-[#AAD6FF] bg-white px-5 py-4 shadow-[0px_-2px_4px_0px_#C0E0FF] sm:flex-row sm:justify-end">
              <ActionButton
                variant="neutral"
                className="w-full border border-[#AAD6FF] hover:border-[#2350DB] sm:w-auto"
                onClick={() => setImportOpen(false)}
              >
                Hủy
              </ActionButton>
              <ActionButton
                variant="primary"
                icon={<ImportOutlined />}
                className="w-full sm:w-auto"
                disabled={devicesLoading}
                onClick={handleImportKeys}
              >
                Nhập khóa
              </ActionButton>
            </div>
          }
          styles={{
            header: { padding: 0, marginBottom: 0, borderBottom: 'none', background: 'transparent' },
            content: { padding: 0, overflow: 'hidden', borderRadius: 20, background: '#fff' },
            body: { padding: 0 },
            footer: { padding: 0, marginTop: 0, borderTop: 'none' },
          }}
        >
          <div className="bg-slate-50 px-5 py-5">
            <section className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <label htmlFor={`proxy-keys-${fieldName}`} className="text-sm font-medium text-[var(--text-secondary)]">
                Dán danh sách khóa API, mỗi dòng một khóa
              </label>
              <Input.TextArea
                id={`proxy-keys-${fieldName}`}
                value={keyList}
                onChange={(event) => setKeyList(event.target.value)}
                rows={8}
                className="!border-[#A3CCFF]"
              />
              <p className="m-0 text-sm text-[var(--text-tertiary)]">Mỗi khóa sẽ tự gán với một thiết bị chưa được gán.</p>
            </section>
          </div>
        </Modal>
      )}
    </>
  )
}

function SingleProviderApiKey({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  return (
    <ConfigSection title="Khóa API">
      <FloatingField
        name={[fieldName, 'apiKey']}
        watchName={[type, 'providers', fieldName, 'apiKey']}
        label="Khóa API"
        type="password"
        required
        style={STYLES.DEFAULT}
      />
    </ConfigSection>
  )
}
