import { PlusOutlined, CloudUploadOutlined } from '@ant-design/icons'
import type { ReactNode } from 'react'
import { ADB_NODE_OPTIONS } from '../../constants'
import type { AdbNodeConfig, AdbNodeType } from '../../../../types/workFlow.type'
import GradientButton from '@/components/GradientButton'

type Props = {
  onAddNode: (type: AdbNodeType, label: string, config?: AdbNodeConfig) => void
}

type PaletteNodeOption = {
  key: string
  type: AdbNodeType
  label: string
  description: string
  icon: ReactNode
  config?: AdbNodeConfig
}

const PALETTE_NODE_OPTIONS = ADB_NODE_OPTIONS.flatMap<PaletteNodeOption>((item) =>
  item.type === 'get_variable'
    ? [
        {
          ...item,
          key: 'get_variable_phone',
          label: 'Phone',
          description: 'phone / phone_otp',
          config: {
            delaySeconds: 1,
            getVariable: { variableType: 'phone' as const },
          },
        },
        {
          ...item,
          key: 'get_variable_gmail',
          label: 'Gmail',
          description: 'gmail / gmail_otp',
          config: {
            delaySeconds: 1,
            getVariable: { variableType: 'gmail' as const },
          },
        },
      ]
    : [{ ...item, key: item.type, description: item.type }],
)

export default function NodePalette({ onAddNode }: Props) {
  return (
    <div className="workflow-node-palette flex h-full w-[260px] shrink-0 flex-col border-r border-[var(--border-default)] bg-white">
      <div className="shrink-0 border-b border-[var(--border-default)] p-4">
        <div className="text-base font-bold text-[var(--text-primary)]">ADB Nodes</div>
        <div className="mt-1 text-xs text-[#94A3B8]">Chọn hành động để thêm vào workflow</div>
      </div>

      <div className="flex-1 overflow-y-auto p-4">
        <div className="flex flex-col gap-2.5">
          {PALETTE_NODE_OPTIONS.map((item) => (
            <button
              key={item.key}
              type="button"
              onClick={() => onAddNode(item.type, item.label, item.config)}
              className="group flex items-center justify-between rounded-xl border border-[var(--border-default)] bg-white px-3 py-3 text-left transition hover:border-[var(--theme-primary)] hover:bg-[var(--bg-hover)]"
            >
              <div className="flex min-w-0 items-center gap-3">
                <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-blue-600 transition group-hover:bg-blue-100">
                  {item.icon}
                </div>

                <div className="min-w-0">
                  <div className="truncate text-sm font-semibold text-[var(--text-primary)]">{item.label}</div>
                  <div className="truncate text-xs text-[var(--text-tertiary)]">{item.description}</div>
                </div>
              </div>

              <PlusOutlined className="shrink-0 text-[var(--text-muted)] transition group-hover:text-[var(--theme-primary)]" />
            </button>
          ))}
        </div>
      </div>

      <div className="shrink-0 border-t border-[var(--border-default)] p-4">
        <div className="flex justify-center">
          <GradientButton icon={<CloudUploadOutlined />}>Import Flow</GradientButton>
        </div>
      </div>
    </div>
  )
}
