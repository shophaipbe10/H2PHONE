type ProgressStatus = {
  percent: number
  badgeClassName: string
  trackClassName: string
  barClassName: string
  surfaceClassName: string
}

const createStatus = (
  percent: number,
  badgeClassName: string,
  trackClassName: string,
  barClassName: string,
  surfaceClassName: string,
): ProgressStatus => ({ percent, badgeClassName, trackClassName, barClassName, surfaceClassName })

export const getProgressStatus = (completed: number, target: number): ProgressStatus => {
  if (target <= 0) {
    return createStatus(0, 'border-slate-200 bg-slate-50 text-slate-600', 'bg-slate-100', 'bg-slate-400', 'bg-slate-50')
  }

  const percent = Math.min(100, Math.max(0, Math.round((completed / target) * 100)))

  if (percent > 80) {
    return createStatus(percent, 'border-emerald-200 bg-emerald-50 text-emerald-700', 'bg-emerald-100', 'bg-emerald-500', 'bg-emerald-50')
  }
  if (percent > 50) {
    return createStatus(percent, 'border-blue-200 bg-blue-50 text-blue-700', 'bg-blue-100', 'bg-blue-500', 'bg-blue-50')
  }
  if (percent > 30) {
    return createStatus(percent, 'border-amber-200 bg-amber-50 text-amber-700', 'bg-amber-100', 'bg-amber-500', 'bg-amber-50')
  }

  return createStatus(percent, 'border-red-200 bg-red-50 text-red-700', 'bg-red-100', 'bg-red-500', 'bg-red-50')
}

type ProgressIndicatorProps = {
  completed: number
  target: number
  className?: string
}

export function ProgressPercentBadge({ completed, target, className = '' }: ProgressIndicatorProps) {
  const status = getProgressStatus(completed, target)

  return (
    <span className={`inline-flex min-w-14 shrink-0 items-center justify-center rounded-full border px-3 py-1.5 text-xs font-bold ${status.badgeClassName} ${className}`}>
      {status.percent}%
    </span>
  )
}

export function ProgressBar({ completed, target, className = '' }: ProgressIndicatorProps) {
  const status = getProgressStatus(completed, target)

  return (
    <div className={`h-2 overflow-hidden rounded-full ${status.trackClassName} ${className}`}>
      <div className={`h-full rounded-full transition-[width] duration-300 ${status.barClassName}`} style={{ width: `${status.percent}%` }} />
    </div>
  )
}

export default function ProgressIndicator({ completed, target, className = '' }: ProgressIndicatorProps) {
  return (
    <div className={`flex flex-col gap-2 ${className}`}>
      <div className="flex justify-end">
        <ProgressPercentBadge completed={completed} target={target} />
      </div>
      <ProgressBar completed={completed} target={target} />
    </div>
  )
}
