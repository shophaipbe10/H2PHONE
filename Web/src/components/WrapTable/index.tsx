import type { ReactNode } from 'react'

type WrapTableProps = {
  children: ReactNode
  className?: string
  variant?: 'card' | 'embedded'
}

export default function WrapTable({ children, className = '', variant = 'card' }: WrapTableProps) {
  const shellClassName =
    variant === 'card'
      ? 'overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]'
      : 'overflow-hidden bg-white'

  return <div className={`${shellClassName} ${className}`.trim()}>{children}</div>
}
