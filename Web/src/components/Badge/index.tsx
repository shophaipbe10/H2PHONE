import type { HTMLAttributes, ReactNode } from 'react'

export type BadgeTone = 'default' | 'blue' | 'green' | 'success' | 'processing' | 'purple' | 'cyan' | 'warning' | 'error'

type BadgeProps = HTMLAttributes<HTMLSpanElement> & {
  children: ReactNode
  tone?: BadgeTone | string
}

const toneClasses: Record<BadgeTone, string> = {
  default: 'border-slate-200 bg-slate-50 text-slate-600',
  blue: 'border-blue-200 bg-blue-50 text-blue-700',
  green: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  success: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  processing: 'border-blue-200 bg-blue-50 text-blue-700',
  purple: 'border-purple-200 bg-purple-50 text-purple-700',
  cyan: 'border-cyan-200 bg-cyan-50 text-cyan-700',
  warning: 'border-amber-200 bg-amber-50 text-amber-700',
  error: 'border-red-200 bg-red-50 text-red-700',
}

export default function Badge({ children, tone = 'default', className = '', ...props }: BadgeProps) {
  const resolvedTone = tone in toneClasses ? (tone as BadgeTone) : 'default'

  return (
    <span
      {...props}
      className={`inline-flex items-center rounded-full border px-4 py-2 text-xs font-semibold leading-none ${toneClasses[resolvedTone]} ${className}`}
    >
      {children}
    </span>
  )
}
