import { Button, Form, Switch, Tooltip } from 'antd'
import { DeleteOutlined } from '@ant-design/icons'
import { useState } from 'react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'

export default function CodeConfigTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const configs = Form.useWatch('codeConfigs', form) ?? []
  const [selectedIndex, setSelectedIndex] = useState(0)
  const { confirmDelete } = useDeleteConfirmAction()
  const activeIndex = Math.min(selectedIndex, Math.max(0, configs.length - 1))

  return (
    <>
      <Form.List name="codeConfigs">
        {(fields, { add, remove }) => (
          <div className="grid gap-4 xl:grid-cols-[260px_minmax(0,1fr)] [&_.ant-form-item]:!mb-0">
            <aside className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <div>
                <h3 className="m-0 text-base font-bold">Bộ mã đã lưu</h3>
                <p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">Bước Vòng lặp luồng chạy sẽ chọn một bộ mã tại đây.</p>
              </div>
              {fields.map((field, index) => {
                const config = configs[index]
                return (
                  <button
                    key={field.key}
                    type="button"
                    onClick={() => setSelectedIndex(index)}
                    className={`rounded-xl border p-3 text-left ${index === activeIndex ? 'border-blue-400 bg-blue-50' : 'border-[#AAD6FF] bg-white hover:bg-[var(--bg-hover)]'}`}
                  >
                    <div className="flex justify-between gap-2">
                      <span className="truncate text-sm font-semibold">{config?.name || `Bộ code ${index + 1}`}</span>
                      <Badge tone={index === activeIndex ? 'blue' : 'default'}>{config?.codes?.length ?? 0} code</Badge>
                    </div>
                  </button>
                )
              })}
              <ActionButton
                variant="secondary"
                onClick={() => {
                  add({
                    id: crypto.randomUUID(),
                    name: `Bộ code ${fields.length + 1}`,
                    codes: [{ value: '', quota: 1, quotaMin: 1, quotaMax: 1, enabled: true }],
                  })
                  setSelectedIndex(fields.length)
                }}
              >
                + Tạo bộ code
              </ActionButton>
            </aside>

            {fields.length === 0 ? (
              <section className="flex min-h-52 items-center justify-center rounded-2xl border border-dashed border-[#AAD6FF] bg-white p-6 text-sm text-[var(--text-tertiary)]">
                Chưa có bộ code. Bấm “Tạo bộ code” để bắt đầu.
              </section>
            ) : (
              <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
                <div className="border-b border-[#AAD6FF] pb-4">
                  <h3 className="m-0 text-base font-bold">Cấu hình code</h3>
                  <p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">Lưu code và quota; không chọn mẫu lượt tại đây.</p>
                </div>
                <FloatingField
                  name={[activeIndex, 'name']}
                  watchName={['codeConfigs', activeIndex, 'name']}
                  label="Tên bộ code"
                  required
                  style={STYLES.DEFAULT}
                />
                <Form.List name={[activeIndex, 'codes']}>
                  {(codeFields, { add: addCode, remove: removeCode }) => (
                    <div className="flex flex-col gap-4">
                      {codeFields.map((field, index) => (
                        <div
                          key={field.key}
                            className="grid gap-4 rounded-xl border border-[#AAD6FF] bg-[var(--bg-layout)] p-4 lg:grid-cols-[minmax(0,1fr)_160px_130px_130px_80px_32px] lg:items-center"
                        >
                          <FloatingField
                            name={[field.name, 'value']}
                            watchName={['codeConfigs', activeIndex, 'codes', field.name, 'value']}
                            label={`Code ${index + 1}`}
                            required
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[field.name, 'tag']}
                            watchName={['codeConfigs', activeIndex, 'codes', field.name, 'tag']}
                            label="Tag"
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[field.name, 'quotaMin']}
                            watchName={['codeConfigs', activeIndex, 'codes', field.name, 'quotaMin']}
                            label="Quota từ"
                            type="number"
                            required
                            rules={[{ type: 'number', min: 1, message: 'Quota phải từ 1 trở lên' }]}
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[field.name, 'quotaMax']}
                            watchName={['codeConfigs', activeIndex, 'codes', field.name, 'quotaMax']}
                            label="Quota đến"
                            type="number"
                            required
                            rules={[{ type: 'number', min: 1, message: 'Quota phải từ 1 trở lên' }]}
                            style={STYLES.DEFAULT}
                          />
                          <div className="flex items-center justify-center">
                            <Form.Item name={[field.name, 'enabled']} valuePropName="checked" className="!mb-0">
                              <Switch aria-label={`Bật hoặc tắt code ${index + 1}`} />
                            </Form.Item>
                          </div>
                          <Tooltip title="Xóa code">
                            <Button
                              danger
                              htmlType="button"
                              icon={<DeleteOutlined />}
                              aria-label={`Xóa code ${index + 1}`}
                              className="!inline-flex !h-8 !w-8 !min-w-8 !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0 [&_.ant-btn-icon]:!inline-flex [&_.ant-btn-icon]:!items-center [&_.ant-btn-icon]:!justify-center [&_.ant-btn-icon]:!leading-none"
                              onClick={() =>
                                confirmDelete({
                                  title: 'Xoá code?',
                                  description: `Code ${index + 1} sẽ bị xoá khỏi bộ code này.`,
                                  confirmText: 'Xoá code',
                                  onConfirm: () => removeCode(field.name),
                                })
                              }
                            />
                          </Tooltip>
                        </div>
                      ))}
                      <ActionButton
                        variant="secondary"
                        onClick={() => addCode({ value: '', quota: 1, quotaMin: 1, quotaMax: 1, enabled: true })}
                      >
                        + Thêm code
                      </ActionButton>
                    </div>
                  )}
                </Form.List>
                <div className="flex flex-wrap justify-end gap-3 border-t border-[#AAD6FF] pt-4">
                  <ActionButton
                    variant="secondary"
                    onClick={() => {
                      const source = configs[activeIndex]
                      if (!source) return
                      add({
                        ...source,
                        id: crypto.randomUUID(),
                        name: `${source.name} (Bản sao)`,
                        codes: source.codes.map((code) => ({ ...code })),
                      })
                      setSelectedIndex(fields.length)
                    }}
                  >
                    Sao chép bộ code
                  </ActionButton>
                  <ActionButton
                    variant="danger"
                    onClick={() =>
                      confirmDelete({
                        title: 'Xoá bộ code?',
                        description: (
                          <>
                            Bộ code <strong>“{configs[activeIndex]?.name || `Bộ code ${activeIndex + 1}`}”</strong> sẽ bị xoá cùng toàn bộ
                            code bên trong.
                          </>
                        ),
                        confirmText: 'Xoá bộ code',
                        onConfirm: () => {
                          remove(activeIndex)
                          setSelectedIndex(Math.max(0, activeIndex - 1))
                        },
                      })
                    }
                  >
                    Xóa bộ code
                  </ActionButton>
                </div>
              </section>
            )}
          </div>
        )}
      </Form.List>
    </>
  )
}
