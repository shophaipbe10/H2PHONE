import { useState } from 'react'
import { DragDropProvider } from '@dnd-kit/react'
import { isSortable, useSortable } from '@dnd-kit/react/sortable'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import HiddenFormField from '@/components/FloatingField/components/HiddenFormField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { DeleteOutlined, DownOutlined, HolderOutlined, PlusOutlined, SettingOutlined } from '@ant-design/icons'
import { Button, Card, Divider, Form, Switch, Tooltip, message } from 'antd'
import { createIpLookupProvider } from '../../providerConfig.factory'
import { ConfigSection } from '../ProviderList/ProviderTypeFields'
import RequestExtraFields from '../RequestExtraFields'

export default function IpLookupConfigTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const reorder = (from: number, to: number, move: (from: number, to: number) => void) => {
    if (from === to || to < 0) return
    move(from, to)
    const providers = form.getFieldValue(['ipLookup', 'providers']) as ProviderConfig['ipLookup']['providers']
    form.setFieldValue(
      ['ipLookup', 'providers'],
      providers.map((provider, priority) => ({ ...provider, priority })),
    )
  }

  return (
    <Card className="!rounded-2xl !border-[#AAD6FF] !bg-[var(--bg-card)] !shadow-[0px_4px_4px_0px_#ACC9FF99] [&_.ant-card-body]:!p-6">
      <Form.List name={['ipLookup', 'providers']}>
        {(fields, { add, remove, move }) => (
          <div className="flex flex-col gap-6">
            <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">Danh sách nhà cung cấp kiểm tra IP</h3>
                <div className="mt-2 text-sm text-[var(--text-tertiary)]">
                  Chỉ một nhà cung cấp được bật. Nếu tắt tất cả, hệ thống dùng dịch vụ kiểm tra IP cũ.
                </div>
              </div>
              <ActionButton htmlType="button" icon={<PlusOutlined />} onClick={() => add(createIpLookupProvider(fields.length))}>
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
                  if (isSortable(source)) reorder(source.initialIndex, source.index, move)
                }}
              >
                <div className="flex flex-col gap-5">
                  {fields.map((field, index) => (
                    <SortableIpProvider key={field.key} id={`ipLookup-${field.key}`} index={index}>
                      {(handleRef) => (
                        <IpProviderFields
                          fieldName={field.name}
                          index={index}
                          onMove={(direction) => reorder(index, index + direction, move)}
                          onRemove={() => remove(field.name)}
                          handleRef={handleRef}
                        />
                      )}
                    </SortableIpProvider>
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

function SortableIpProvider({
  id,
  index,
  children,
}: {
  id: string
  index: number
  children: (handleRef: React.Ref<HTMLButtonElement>) => React.ReactNode
}) {
  const { ref, handleRef, isDragging, isDropTarget } = useSortable({ id, index, group: 'ipLookup' })
  return (
    <div
      ref={ref}
      className={`${isDragging ? 'relative z-10 opacity-90' : ''} ${isDropTarget ? 'rounded-2xl ring-2 ring-blue-500 ring-offset-2' : ''}`}
    >
      {children(handleRef as React.Ref<HTMLButtonElement>)}
    </div>
  )
}

function IpProviderFields({
  fieldName,
  index,
  onMove,
  onRemove,
  handleRef,
}: {
  fieldName: number
  index: number
  onMove: (direction: -1 | 1) => void
  onRemove: () => void
  handleRef: React.Ref<HTMLButtonElement>
}) {
  const form = Form.useFormInstance<ProviderConfig>()
  const [expanded, setExpanded] = useState(false)
  const { confirmDelete } = useDeleteConfirmAction()
  const provider = Form.useWatch(['ipLookup', 'providers', fieldName], form) as ProviderConfig['ipLookup']['providers'][number] | undefined
  const name = provider?.name || `Nhà cung cấp ${index + 1}`
  const enabled = provider?.enabled === true

  return (
    <div className="rounded-2xl border border-[#AAD6FF] bg-[var(--bg-card)] p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <HiddenFormField name={[fieldName, 'id']} />
      <HiddenFormField name={[fieldName, 'priority']} />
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
              aria-label={`Kéo sắp xếp ${name}; dùng phím lên hoặc xuống`}
              title="Kéo cả thẻ để sắp xếp vị trí"
              className="flex h-8 w-8 shrink-0 touch-none cursor-grab items-center justify-center rounded-lg text-slate-500 hover:bg-blue-50 hover:text-blue-600 active:cursor-grabbing"
            >
              <HolderOutlined />
            </button>
            <button
              type="button"
              aria-expanded={expanded}
              onClick={() => setExpanded((value) => !value)}
              className="flex min-w-0 items-center gap-3 text-left"
            >
              <Badge tone={enabled ? 'success' : 'default'}>{enabled ? 'Đang bật' : 'Đã tắt'}</Badge>
              <span className="min-w-0 truncate font-semibold text-[var(--text-primary)]">{name}</span>
              <DownOutlined
                className={`shrink-0 text-xs text-[var(--theme-primary)] transition-transform ${expanded ? 'rotate-180' : ''}`}
              />
            </button>
          </div>
          <div className="flex items-center gap-2">
            <Form.Item name={[fieldName, 'enabled']} valuePropName="checked" className="!mb-0">
              <Switch
                onChange={(checked) => {
                  if (!checked) return
                  const providers = form.getFieldValue(['ipLookup', 'providers']) as ProviderConfig['ipLookup']['providers']
                  form.setFieldValue(
                    ['ipLookup', 'providers'],
                    providers.map((item, position) => ({ ...item, enabled: position === fieldName })),
                  )
                }}
              />
            </Form.Item>
            <Button
              danger
              htmlType="button"
              icon={<DeleteOutlined />}
              aria-label="Xóa nhà cung cấp"
              className="!inline-flex !h-8 !w-8 !min-w-8 !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0"
              onClick={() =>
                confirmDelete({
                  title: 'Xóa nhà cung cấp?',
                  description: (
                    <>
                      Nhà cung cấp <strong>“{name}”</strong> sẽ bị xóa khỏi cấu hình.
                    </>
                  ),
                  confirmText: 'Xóa nhà cung cấp',
                  onConfirm: onRemove,
                })
              }
            />
          </div>
        </div>
        {expanded && (
          <ConfigSection title="Thông tin nhà cung cấp">
            <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
              <FloatingField
                name={[fieldName, 'name']}
                watchName={['ipLookup', 'providers', fieldName, 'name']}
                label="Tên nhà cung cấp"
                required
                style={STYLES.DEFAULT}
              />
              <FloatingField
                name={[fieldName, 'baseUrl']}
                watchName={['ipLookup', 'providers', fieldName, 'baseUrl']}
                label="Base URL"
                style={STYLES.DEFAULT}
              />
            </div>
          </ConfigSection>
        )}
        {expanded && (
          <ConfigSection title="API kiểm tra IP">
            <div className="grid gap-4 md:grid-cols-2">
              <div className="grid gap-4 md:col-span-2 md:grid-cols-[140px_1fr]">
                <FloatingField
                  name={[fieldName, 'method']}
                  watchName={['ipLookup', 'providers', fieldName, 'method']}
                  label="Method"
                  type="select"
                  required
                  style={STYLES.DEFAULT}
                  options={[
                    { label: 'GET', value: 'GET' },
                    { label: 'POST', value: 'POST' },
                  ]}
                />
                <FloatingField
                  name={[fieldName, 'url']}
                  watchName={['ipLookup', 'providers', fieldName, 'url']}
                  label="API lấy thông tin IP"
                  required
                  style={STYLES.DEFAULT}
                  tabFillValue="{{baseUrl}}"
                />
              </div>
              <div className="md:col-span-2">
                <RequestExtraFields
                  configType="ipLookup"
                  fieldName={fieldName}
                  headerExample='{"X-API-KEY":"your-key"}'
                  bodyExample='{"host":"{{host}}"}'
                />
              </div>
              <div className="grid gap-4 md:col-span-2 md:grid-cols-2 lg:grid-cols-[1fr_1fr_180px]">
                <FloatingField
                  name={[fieldName, 'ispPath']}
                  watchName={['ipLookup', 'providers', fieldName, 'ispPath']}
                  label="ISP response path"
                  required
                  style={STYLES.DEFAULT}
                />
                <FloatingField
                  name={[fieldName, 'provincePath']}
                  watchName={['ipLookup', 'providers', fieldName, 'provincePath']}
                  label="Province response path"
                  style={STYLES.DEFAULT}
                />
                <div className="md:col-span-2 lg:col-span-1">
                  <FloatingField
                    name={[fieldName, 'locationSeparator']}
                    watchName={['ipLookup', 'providers', fieldName, 'locationSeparator']}
                    label="Dấu nối Vị trí"
                    style={STYLES.DEFAULT}
                  />
                </div>
              </div>
              <div className="md:col-span-2">
                <FloatingField
                  name={[fieldName, 'locationPaths']}
                  watchName={['ipLookup', 'providers', fieldName, 'locationPaths']}
                  label="Location response paths (mỗi dòng một đường dẫn)"
                  type="textarea"
                  style={STYLES.DEFAULT}
                />
              </div>
            </div>
          </ConfigSection>
        )}
        {expanded && <Divider className="!m-0" />}
        {expanded && (
          <div className="flex items-center gap-2 text-sm text-[var(--text-tertiary)]">
            <SettingOutlined />
            <span>Có thể dùng biến trong API và Body:</span>
            {(['{{baseUrl}}', '{{host}}'] as const).map((variable, index) => (
              <Tooltip key={variable} title="Nhấn để sao chép" rootClassName="provider-variable-tooltip">
                <button
                  type="button"
                  className="cursor-pointer text-[var(--theme-primary)] hover:underline"
                  aria-label={`Sao chép ${variable}`}
                  onClick={async () => {
                    try {
                      await navigator.clipboard.writeText(variable)
                      message.success(`Đã sao chép ${variable}`)
                    } catch {
                      message.error('Không thể sao chép biến')
                    }
                  }}
                >
                  {variable}
                  {index === 0 ? ',' : '.'}
                </button>
              </Tooltip>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}
