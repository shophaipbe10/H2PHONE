import type { ButtonHTMLAttributes, ReactNode } from 'react'

type Props = Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'type'> & {
  active?: boolean
  icon?: ReactNode
}

export default function ChoiceButton({ active = false, icon, children, className = '', ...props }: Props) {
  return (
    <button
      {...props}
      type="button"
      aria-pressed={active}
      className={[
        'inline-flex min-h-9 items-center justify-center gap-2 rounded-lg border px-3 py-2 text-left text-xs font-medium transition-colors',
        'disabled:cursor-not-allowed disabled:opacity-60',
        active
          ? 'border-blue-500 bg-blue-50 text-blue-700'
          : 'border-slate-200 bg-white text-[var(--text-secondary)] hover:border-blue-300 hover:bg-blue-50',
        className,
      ].join(' ')}
    >
      {icon && <span className="flex shrink-0 items-center justify-center text-blue-600">{icon}</span>}
      <span className="min-w-0">{children}</span>
    </button>
  )
}
