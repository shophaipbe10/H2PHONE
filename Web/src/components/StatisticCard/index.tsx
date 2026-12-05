import type { ReactNode } from 'react'

export type StatisticCardTone = 'blue' | 'violet' | 'emerald' | 'amber' | 'cyan'

type StatisticCardProps = {
  label: ReactNode
  value: ReactNode
  badge?: ReactNode
  description?: ReactNode
  tone?: StatisticCardTone
  className?: string
}

const toneClasses: Record<StatisticCardTone, { card: string; label: string; value: string; badge: string }> = {
  blue: {
    card: 'border-blue-200 bg-gradient-to-br from-blue-50 to-white',
    label: 'text-blue-700',
    value: 'text-blue-950',
    badge: 'border-blue-200 bg-blue-100 text-blue-700',
  },
  violet: {
    card: 'border-violet-200 bg-gradient-to-br from-violet-50 to-white',
    label: 'text-violet-700',
    value: 'text-violet-950',
    badge: 'border-violet-200 bg-violet-100 text-violet-700',
  },
  emerald: {
    card: 'border-emerald-200 bg-gradient-to-br from-emerald-50 to-white',
    label: 'text-emerald-700',
    value: 'text-emerald-950',
    badge: 'border-emerald-200 bg-emerald-100 text-emerald-700',
  },
  amber: {
    card: 'border-amber-200 bg-gradient-to-br from-amber-50 to-white',
    label: 'text-amber-700',
    value: 'text-amber-950',
    badge: 'border-amber-200 bg-amber-100 text-amber-700',
  },
  cyan: {
    card: 'border-cyan-200 bg-gradient-to-br from-cyan-50 to-white',
    label: 'text-cyan-700',
    value: 'text-cyan-950',
    badge: 'border-cyan-200 bg-cyan-100 text-cyan-700',
  },
}

export default function StatisticCard({ label, value, badge, description, tone = 'blue', className = '' }: StatisticCardProps) {
  const styles = toneClasses[tone]

  return (
    <article
      className={`rounded-2xl border p-4 shadow-[0px_4px_4px_0px_#ACC9FF66] ${styles.card} ${className}`}
    >
      <div className={`text-xs font-semibold ${styles.label}`}>{label}</div>
      <div className="mt-2 flex items-center justify-between gap-3">
        <div className={`text-2xl font-bold tabular-nums ${styles.value}`}>{value}</div>
        {badge ? (
          <span className={`inline-flex items-center rounded-full border px-3 py-1.5 text-xs font-semibold leading-none ${styles.badge}`}>
            {badge}
          </span>
        ) : null}
      </div>
      {description ? <div className="mt-2 text-xs text-[var(--text-secondary)]">{description}</div> : null}
    </article>
  )
}
