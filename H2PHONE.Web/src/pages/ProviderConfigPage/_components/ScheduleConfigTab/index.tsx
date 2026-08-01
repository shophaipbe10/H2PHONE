import { Button, Form, Tooltip } from 'antd'
import { DeleteOutlined } from '@ant-design/icons'
import { useState } from 'react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import Badge from '@/components/Badge'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'

export default function ScheduleConfigTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const configs = Form.useWatch('scheduleConfigs', form) ?? []
  const [selectedIndex, setSelectedIndex] = useState(0)
  const { confirmDelete } = useDeleteConfirmAction()
  const activeIndex = Math.min(selectedIndex, Math.max(0, configs.length - 1))

  return (
    <>
      <Form.List name="scheduleConfigs">
        {(fields, { add, remove }) => (
          <div className="grid gap-4 xl:grid-cols-[260px_minmax(0,1fr)] [&_.ant-form-item]:!mb-0">
            <aside className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <div>
                <h3 className="m-0 text-base font-bold">Mẫu lượt đã lưu</h3>
                <p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">Mẫu chỉ lưu tên và vị trí lượt, không lưu luồng chạy.</p>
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
                      <span className="truncate text-sm font-semibold">{config?.name || `Mẫu lượt ${index + 1}`}</span>
                      <Badge tone={index === activeIndex ? 'blue' : 'default'}>{config?.cycleLength ?? 1}</Badge>
                    </div>
                    <div className="mt-1 text-xs text-[var(--text-tertiary)]">{config?.groups?.length ?? 0} nhóm lượt</div>
                  </button>
                )
              })}
              <ActionButton
                variant="secondary"
                onClick={() => {
                  add({ id: crypto.randomUUID(), name: `Mẫu lượt ${fields.length + 1}`, cycleLength: 20, groups: [] })
                  setSelectedIndex(fields.length)
                }}
              >
                + Tạo mẫu lượt
              </ActionButton>
            </aside>

            {fields.length === 0 ? (
              <section className="flex min-h-52 items-center justify-center rounded-2xl border border-dashed border-[#AAD6FF] bg-white p-6 text-sm text-[var(--text-tertiary)]">
                Chưa có mẫu lượt. Bấm “Tạo mẫu lượt” để bắt đầu.
              </section>
            ) : (
              <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
                <div className="border-b border-[#AAD6FF] pb-4">
                  <h3 className="m-0 text-base font-bold">Cấu hình lượt</h3>
                  <p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">
                    Luồng cho từng tên lượt sẽ được gán trong bước Vòng lặp luồng chạy.
                  </p>
                </div>
                <div className="grid gap-4 md:grid-cols-2">
                  <FloatingField
                    name={[activeIndex, 'name']}
                    watchName={['scheduleConfigs', activeIndex, 'name']}
                    label="Tên mẫu lượt"
                    required
                    style={STYLES.DEFAULT}
                  />
                  <FloatingField
                    name={[activeIndex, 'cycleLength']}
                    watchName={['scheduleConfigs', activeIndex, 'cycleLength']}
                    label="Độ dài chu kỳ"
                    type="number"
                    required
                    rules={[{ type: 'number', min: 1 }]}
                    style={STYLES.DEFAULT}
                  />
                </div>
                <Form.List name={[activeIndex, 'groups']}>
                  {(groupFields, { add: addGroup, remove: removeGroup }) => (
                    <div className="flex flex-col gap-4">
                      <div>
                        <h4 className="m-0 text-sm font-bold">Các tên lượt</h4>
                        <p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">
                          Hỗ trợ từng số và khoảng, ví dụ 1, 5, 10 hoặc 2-4, 6-9.
                        </p>
                      </div>
                      {groupFields.map((field, index) => (
                        <div
                          key={field.key}
                          className="grid gap-3 rounded-xl border border-[#AAD6FF] bg-[var(--bg-layout)] p-4 md:grid-cols-[minmax(150px,0.6fr)_minmax(0,1fr)_32px] md:items-center"
                        >
                          <FloatingField
                            name={[field.name, 'name']}
                            watchName={['scheduleConfigs', activeIndex, 'groups', field.name, 'name']}
                            label="Tên lượt"
                            required
                            style={STYLES.DEFAULT}
                          />
                          <FloatingField
                            name={[field.name, 'positions']}
                            watchName={['scheduleConfigs', activeIndex, 'groups', field.name, 'positions']}
                            label="Các lượt"
                            required
                            style={STYLES.DEFAULT}
                          />
                          <div className="flex items-center justify-center">
                            <Tooltip title="Xóa tên lượt">
                              <Button
                                danger
                                htmlType="button"
                                icon={<DeleteOutlined />}
                                aria-label={`Xóa tên lượt ${index + 1}`}
                                className="!inline-flex !h-8 !w-8 !min-w-8 !items-center !justify-center !p-0 [&_.ant-btn-icon]:!m-0 [&_.ant-btn-icon]:!inline-flex [&_.ant-btn-icon]:!items-center [&_.ant-btn-icon]:!justify-center [&_.ant-btn-icon]:!leading-none"
                                onClick={() =>
                                  confirmDelete({
                                    title: 'Xoá tên lượt?',
                                    description: `Tên lượt ${index + 1} sẽ bị xoá khỏi mẫu này.`,
                                    confirmText: 'Xoá tên lượt',
                                    onConfirm: () => removeGroup(field.name),
                                  })
                                }
                              />
                            </Tooltip>
                          </div>
                        </div>
                      ))}
                      <ActionButton variant="secondary" onClick={() => addGroup({ id: crypto.randomUUID(), name: '', positions: '' })}>
                        + Thêm tên lượt
                      </ActionButton>
                    </div>
                  )}
                </Form.List>
                <div className="flex justify-end border-t border-[#AAD6FF] pt-4">
                  <ActionButton
                    variant="danger"
                    onClick={() =>
                      confirmDelete({
                        title: 'Xoá mẫu lượt?',
                        description: (
                          <>
                            Mẫu lượt <strong>“{configs[activeIndex]?.name || `Mẫu lượt ${activeIndex + 1}`}”</strong> sẽ bị xoá cùng các tên
                            lượt bên trong.
                          </>
                        ),
                        confirmText: 'Xoá mẫu lượt',
                        onConfirm: () => {
                          remove(activeIndex)
                          setSelectedIndex(Math.max(0, activeIndex - 1))
                        },
                      })
                    }
                  >
                    Xóa mẫu lượt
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
