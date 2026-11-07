import { Button, Form, Switch, Tooltip } from 'antd'
import { DeleteOutlined } from '@ant-design/icons'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'

export default function FallbackCodeTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const codes = Form.useWatch('fallbackCodes', form) ?? []
  const { confirmDelete } = useDeleteConfirmAction()

  const setActiveCode = (index: number, enabled: boolean) => {
    form.setFieldValue(
      'fallbackCodes',
      codes.map((code, codeIndex) => ({
        ...code,
        enabled: codeIndex === index ? enabled : enabled ? false : code.enabled,
      })),
    )
  }

  return (
    <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <div>
        <h3 className="m-0 text-base font-bold">Code Fallback</h3>
        <p className="mb-0 mt-1 text-sm text-[var(--text-tertiary)]">
          Khi chạy flow riêng, {'{{linkCode}}'} dùng CODE đang bật. Bật một CODE sẽ tự tắt CODE còn lại.
        </p>
      </div>
      <Form.List name="fallbackCodes">
        {(fields, { add, remove }) => (
          <div className="flex flex-col gap-4">
            {fields.map((field, index) => (
              <div
                key={field.key}
                className="grid grid-cols-[minmax(0,1fr)_44px_32px] items-center gap-2 rounded-lg border border-[#AAD6FF] bg-[var(--bg-layout)] p-2 sm:grid-cols-[minmax(0,1fr)_44px_32px] sm:gap-3 sm:px-3"
              >
                <div className="min-w-0">
                  <FloatingField
                    name={[field.name, 'value']}
                    watchName={['fallbackCodes', field.name, 'value']}
                    label={`CODE ${index + 1}`}
                    required
                    style={STYLES.DEFAULT}
                  />
                </div>

                <Switch
                  className="justify-self-center"
                  checked={Boolean(codes[index]?.enabled)}
                  onChange={(enabled) => setActiveCode(index, enabled)}
                  aria-label={`Bật hoặc tắt CODE ${index + 1}`}
                />

                <Tooltip title="Xóa CODE">
                  <Button
                    danger
                    htmlType="button"
                    icon={<DeleteOutlined />}
                    aria-label={`Xóa CODE ${index + 1}`}
                    onClick={() =>
                      confirmDelete({
                        title: 'Xóa Code Fallback?',
                        description: `CODE ${index + 1} sẽ bị xóa khỏi danh sách.`,
                        confirmText: 'Xóa CODE',
                        onConfirm: () => remove(field.name),
                      })
                    }
                  />
                </Tooltip>
              </div>
            ))}

            <ActionButton
              variant="secondary"
              className="self-start"
              onClick={() => add({ id: crypto.randomUUID(), value: '', enabled: fields.length === 0 })}
            >
              + Thêm CODE
            </ActionButton>
          </div>
        )}
      </Form.List>
    </section>
  )
}
