import { Button, Form, Switch, Tooltip } from 'antd'
import { DeleteOutlined } from '@ant-design/icons'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'

const variableOptions = [
  { label: '{{code}}', value: 'code' },
  { label: '{{account}}', value: 'account' },
  { label: '{{password}}', value: 'password' },
  { label: '{{proxy}}', value: 'proxy' },
]

export default function FallbackCodeTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const fallbacks = Form.useWatch('fallbacks', form) ?? []
  const { confirmDelete } = useDeleteConfirmAction()

  const setEnabled = (index: number, enabled: boolean) => {
    form.setFieldValue('fallbacks', fallbacks.map((item, itemIndex) => (
      itemIndex === index ? { ...item, enabled } : item
    )))
  }

  return (
    <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <div>
        <h3 className="m-0 text-base font-bold">Fallback</h3>
        <p className="mb-0 mt-1 text-sm text-[var(--text-tertiary)]">
          Khi flow chưa có biến, nội dung Fallback sẽ được dùng cho biến đó.
        </p>
      </div>
      <Form.List name="fallbacks">
        {(fields, { add, remove }) => (
          <div className="flex flex-col gap-4">
            {fields.map((field, index) => (
              <div key={field.key} className="flex min-w-0 flex-col gap-3 rounded-xl border border-[#AAD6FF] bg-[var(--bg-layout)] p-3 sm:flex-row sm:items-center">
                <div className="min-w-0 flex-1 sm:max-w-56">
                  <FloatingField
                    name={[field.name, 'variable']}
                    watchName={['fallbacks', field.name, 'variable']}
                    label="Biến"
                    type="select"
                    options={variableOptions}
                    required
                    rules={[
                      { required: true, message: 'Vui lòng chọn biến' },
                      () => ({ validator: (_, value) => {
                        const items = form.getFieldValue('fallbacks') ?? []
                        return items.filter((item: { variable?: string }) => item?.variable === value).length > 1
                          ? Promise.reject(new Error('Mỗi biến chỉ được có một Fallback'))
                          : Promise.resolve()
                      } }),
                    ]}
                    style={STYLES.DEFAULT}
                  />
                </div>
                <div className="min-w-0 flex-1">
                  <FloatingField
                    name={[field.name, 'value']}
                    watchName={['fallbacks', field.name, 'value']}
                    label="Nội dung"
                    required
                    style={STYLES.DEFAULT}
                  />
                </div>
                <div className="flex items-center justify-center gap-3 self-center sm:self-auto">
                  <Switch
                    checked={fallbacks[index]?.enabled ?? true}
                    onChange={(enabled) => setEnabled(index, enabled)}
                    aria-label={`Bật hoặc tắt Fallback ${index + 1}`}
                  />
                  <Tooltip title="Xóa Fallback">
                    <Button
                      danger
                      htmlType="button"
                      icon={<DeleteOutlined />}
                      aria-label={`Xóa Fallback ${index + 1}`}
                      onClick={() => confirmDelete({
                        title: 'Xóa Fallback?',
                        description: `Fallback ${index + 1} sẽ bị xóa khỏi danh sách.`,
                        confirmText: 'Xóa Fallback',
                        onConfirm: () => remove(field.name),
                      })}
                    />
                  </Tooltip>
                </div>
              </div>
            ))}
            <ActionButton variant="secondary" className="self-start" onClick={() => add({ id: crypto.randomUUID(), variable: undefined, value: '', enabled: true })}>
              + Thêm Fallback
            </ActionButton>
          </div>
        )}
      </Form.List>
    </section>
  )
}
