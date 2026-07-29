import { Form, Switch } from 'antd'
import { useState } from 'react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import Badge from '@/components/Badge'
import type { ProviderConfig } from '@/types/providerConfig.type'

export default function LinkConfigTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const configs = Form.useWatch('linkConfigs', form) ?? []
  const [selectedIndex, setSelectedIndex] = useState(0)
  const activeIndex = Math.min(selectedIndex, Math.max(0, configs.length - 1))

  return (
    <Form.List name="linkConfigs">
      {(fields, { add, remove }) => (
        <div className="grid gap-4 xl:grid-cols-[260px_minmax(0,1fr)] [&_.ant-form-item]:!mb-0">
          <aside className="flex flex-col gap-3 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div><h3 className="m-0 text-base font-bold">Bộ code đã lưu</h3><p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">Node Vòng lặp workflow sẽ chọn một bộ code tại đây.</p></div>
            {fields.map((field, index) => {
              const config = configs[index]
              return <button key={field.key} type="button" onClick={() => setSelectedIndex(index)} className={`rounded-xl border p-3 text-left ${index === activeIndex ? 'border-blue-400 bg-blue-50' : 'border-[#AAD6FF] bg-white hover:bg-[var(--bg-hover)]'}`}><div className="flex justify-between gap-2"><span className="truncate text-sm font-semibold">{config?.name || `Bộ code ${index + 1}`}</span><Badge tone={index === activeIndex ? 'blue' : 'default'}>{config?.links?.length ?? 0} code</Badge></div></button>
            })}
            <GradientButton variant="secondary" onClick={() => { add({ id: crypto.randomUUID(), name: `Bộ code ${fields.length + 1}`, links: [{ value: '', quota: 1, enabled: true }] }); setSelectedIndex(fields.length) }}>+ Tạo bộ code</GradientButton>
          </aside>

          {fields.length === 0 ? (
            <section className="flex min-h-52 items-center justify-center rounded-2xl border border-dashed border-[#AAD6FF] bg-white p-6 text-sm text-[var(--text-tertiary)]">Chưa có bộ code. Bấm “Tạo bộ code” để bắt đầu.</section>
          ) : (
            <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
              <div className="border-b border-[#AAD6FF] pb-4"><h3 className="m-0 text-base font-bold">Cấu hình code</h3><p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">Lưu code và quota; không chọn mẫu lượt tại đây.</p></div>
              <FloatingField name={[activeIndex, 'name']} watchName={['linkConfigs', activeIndex, 'name']} label="Tên bộ code" required style={STYLES.DEFAULT} />
              <Form.List name={[activeIndex, 'links']}>
                {(linkFields, { add: addLink, remove: removeLink }) => <div className="flex flex-col gap-4">{linkFields.map((field, index) => <div key={field.key} className="grid gap-4 rounded-xl border border-[#AAD6FF] bg-[var(--bg-layout)] p-4 lg:grid-cols-[minmax(0,1fr)_160px_auto_auto] lg:items-end"><FloatingField name={[field.name, 'value']} watchName={['linkConfigs', activeIndex, 'links', field.name, 'value']} label={`Code ${index + 1}`} required style={STYLES.DEFAULT} /><FloatingField name={[field.name, 'quota']} watchName={['linkConfigs', activeIndex, 'links', field.name, 'quota']} label="Quota" type="number" required rules={[{ type: 'number', min: 1, message: 'Quota phải từ 1 trở lên' }]} style={STYLES.DEFAULT} /><Form.Item name={[field.name, 'enabled']} valuePropName="checked"><Switch aria-label={`Bật hoặc tắt code ${index + 1}`} /></Form.Item><GradientButton variant="danger" onClick={() => removeLink(field.name)}>Xóa</GradientButton></div>)}<GradientButton variant="secondary" onClick={() => addLink({ value: '', quota: 1, enabled: true })}>+ Thêm code</GradientButton></div>}
              </Form.List>
              <div className="flex flex-wrap justify-end gap-3 border-t border-[#AAD6FF] pt-4"><GradientButton variant="secondary" onClick={() => { const source = configs[activeIndex]; if (!source) return; add({ ...source, id: crypto.randomUUID(), name: `${source.name} (Bản sao)`, links: source.links.map((link) => ({ ...link })) }); setSelectedIndex(fields.length) }}>Sao chép bộ code</GradientButton><GradientButton variant="danger" onClick={() => { remove(activeIndex); setSelectedIndex(Math.max(0, activeIndex - 1)) }}>Xóa bộ code</GradientButton></div>
            </section>
          )}
        </div>
      )}
    </Form.List>
  )
}
