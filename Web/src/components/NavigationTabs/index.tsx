import { Tabs } from 'antd'
import type { ReactNode } from 'react'
import './navigation-tabs.css'

export type NavigationTabItem = {
  key: string
  label: string
  icon?: ReactNode
  count?: number
  children?: ReactNode
  forceRender?: boolean
}

type Props = {
  activeKey: string
  items: NavigationTabItem[]
  onChange: (key: string) => void
  className?: string
  compact?: boolean
  fullWidth?: boolean
}

export default function NavigationTabs({ activeKey, items, onChange, className = '', compact = false, fullWidth = false }: Props) {
  return (
    <Tabs
      className={`navigation-tabs ${compact ? 'navigation-tabs--compact' : ''} ${fullWidth ? 'navigation-tabs--full-width' : ''} ${className}`}
      activeKey={activeKey}
      onChange={onChange}
      items={items.map(({ label, icon, count, ...item }) => ({
        ...item,
        label: (
          <span className="navigation-tab-label inline-flex items-center gap-2.5">
            {icon && <span className="navigation-tab-icon flex h-8 w-6 shrink-0 items-center justify-center text-blue-600">{icon}</span>}
            <span className="whitespace-nowrap font-semibold">{label}</span>
            {count !== undefined && <span className="navigation-tab-count inline-flex h-6 min-w-6 shrink-0 items-center justify-center rounded-full border border-blue-100 bg-white px-1.5 text-xs font-bold text-blue-600">{count}</span>}
          </span>
        ),
      }))}
    />
  )
}
