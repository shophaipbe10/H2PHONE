import type { ReactNode } from 'react'

type PageSectionHeaderProps = {
  icon: ReactNode
  title: ReactNode
  description?: ReactNode
  actions?: ReactNode
  className?: string
}

export default function PageSectionHeader({
  icon,
  title,
  description,
  actions,
  className = '',
}: PageSectionHeaderProps) {
  return (
    <section
      className={[
        'rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99] sm:p-5',
        className,
      ].join(' ')}
    >
      <div className="flex flex-col gap-4 2xl:flex-row 2xl:items-center 2xl:justify-between">
        <div className="flex min-w-0 items-center gap-3">
          <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl bg-blue-600 text-lg text-white">
            {icon}
          </div>
          <div className="min-w-0">
            <h2 className="m-0 text-lg font-bold text-[var(--text-primary)] sm:text-xl">{title}</h2>
            {description ? <div className="mt-1 text-sm text-[var(--text-tertiary)]">{description}</div> : null}
          </div>
        </div>

        {actions ? <div className="flex w-full flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center 2xl:w-auto 2xl:flex-nowrap">{actions}</div> : null}
      </div>
    </section>
  )
}
