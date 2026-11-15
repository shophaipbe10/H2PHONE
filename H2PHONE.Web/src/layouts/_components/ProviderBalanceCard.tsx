import { useEffect, useMemo, useState } from 'react'
import { Image, Skeleton, Tooltip } from 'antd'
import { IMAGES } from '@/constants/IMAGES'
import Badge from '@/components/Badge'
import type { ProviderBalance } from '@/types/providerConfig.type'

type ProviderBalanceCardProps = {
  balances: ProviderBalance[]
  loading: boolean
  refreshing: boolean
  pollingIntervalMs: number
  onRefresh: () => void
}

const formatBalance = (balance: number, currency: string) => {
  const normalizedCurrency = currency.trim().toUpperCase()
  const safeCurrency = normalizedCurrency === 'USD' ? 'USD' : 'VND'

  return new Intl.NumberFormat(safeCurrency === 'VND' ? 'vi-VN' : 'en-US', {
    style: 'currency',
    currency: safeCurrency,
    maximumFractionDigits: 2,
  }).format(balance)
}

const formatRemainingTime = (remainingSeconds: number) => {
  const minutes = Math.floor(remainingSeconds / 60)
  const seconds = remainingSeconds % 60
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
}

export default function ProviderBalanceCard({ balances, loading, refreshing, pollingIntervalMs, onRefresh }: ProviderBalanceCardProps) {
  const [now, setNow] = useState(0)

  const lastCheckedAt = useMemo(() => balances.reduce((latest, item) => Math.max(latest, Date.parse(item.checkedAt) || 0), 0), [balances])

  useEffect(() => {
    const updateNow = () => setNow(Date.now())
    updateNow()
    const intervalId = window.setInterval(updateNow, 1000)
    return () => window.clearInterval(intervalId)
  }, [])

  const remainingSeconds =
    lastCheckedAt && now ? Math.max(0, Math.ceil((lastCheckedAt + pollingIntervalMs - now) / 1000)) : Math.ceil(pollingIntervalMs / 1000)

  if (!loading && balances.length === 0) return null

  return (
    <section className="relative mt-auto shrink-0 overflow-hidden rounded-2xl border border-blue-200 bg-gradient-to-br from-white via-blue-50/80 to-cyan-50/70 p-3 shadow-[0_8px_24px_-12px_rgba(37,99,235,0.55)]">
      <div className="pointer-events-none absolute -right-10 -top-12 h-28 w-28 rounded-full bg-blue-200/30 blur-2xl" />

      <div className="flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-2">
          <Image
            preview={false}
            src={IMAGES.logo}
            alt="H2 PHONE"
            width={38}
            height={38}
            className="!block shrink-0 rounded-xl border-2 border-white object-cover shadow-md ring-1 ring-blue-200"
          />
          <div className="min-w-0">
            <div className="truncate text-sm font-bold text-[var(--text-primary)]">Ví nhà cung cấp</div>
            <div className="flex items-center gap-1.5">
              <div className="truncate text-[10px] font-medium text-[var(--text-tertiary)]">Số dư khả dụng</div>
              {!loading && <Badge tone="blue" aria-label={`${balances.length} nhà cung cấp đang bật hiển thị số dư`} className="shrink-0 !px-1.5 !py-0.5">{balances.length}</Badge>}
            </div>
          </div>
        </div>
        <Tooltip title="Làm mới số dư">
          <button
            type="button"
            aria-label="Làm mới số dư nhà cung cấp"
            disabled={refreshing}
            onClick={onRefresh}
            className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full border border-blue-100 bg-white/80 text-[var(--theme-primary)] shadow-sm disabled:opacity-60"
          >
            <svg
              aria-hidden="true"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
              className={`block h-4 w-4 ${refreshing ? 'animate-spin' : ''}`}
            >
              <path d="M20 11a8 8 0 1 0-2.35 5.65" />
              <path d="M20 4v7h-7" />
            </svg>
          </button>
        </Tooltip>
      </div>

      {loading ? (
        <Skeleton active title={false} paragraph={{ rows: 2, width: ['100%', '76%'] }} className="mt-3" />
      ) : (
        <div className="mt-3 flex max-h-[200px] flex-col gap-2 overflow-y-auto pr-1">
          {balances.map((item) => (
            <div
              key={`${item.providerType}:${item.providerId}`}
              className="relative shrink-0 overflow-hidden rounded-xl border border-white/90 bg-white/85 p-3 shadow-[0_3px_12px_-8px_rgba(15,23,42,0.6)] backdrop-blur-sm"
            >
              <div className="absolute inset-y-2 left-0 w-1 rounded-r-full bg-gradient-to-b from-blue-500 to-cyan-400" />
              <div className="flex items-center justify-between gap-3 pl-1.5">
                <div className="min-w-0">
                  <Tooltip title={item.providerName}>
                    <div className="truncate text-xs font-bold text-[var(--text-primary)]">{item.providerName}</div>
                  </Tooltip>
                  <div className="mt-0.5 text-[10px] font-medium text-[var(--text-tertiary)]">Khả dụng</div>
                </div>
                {item.success && item.balance != null ? (
                  <span className="shrink-0 rounded-lg bg-emerald-50 px-2 py-1 text-sm font-extrabold tabular-nums text-emerald-700 ring-1 ring-inset ring-emerald-200/80">
                    {formatBalance(item.balance, item.currency)}
                  </span>
                ) : (
                  <Tooltip title={item.errorMessage || 'Không lấy được số dư'}>
                    <span className="shrink-0 rounded-lg bg-red-50 px-2 py-1 text-xs font-bold text-red-600 ring-1 ring-inset ring-red-200">
                      Lỗi số dư
                    </span>
                  </Tooltip>
                )}
              </div>
            </div>
          ))}
        </div>
      )}

      <div className="mt-2 flex items-center gap-1.5 text-xs font-medium tabular-nums text-[var(--text-tertiary)]">
        <span className={`h-1.5 w-1.5 rounded-full ${refreshing ? 'animate-pulse bg-amber-400' : 'bg-emerald-400'}`} />
        {refreshing ? 'Đang cập nhật số dư...' : `Tự cập nhật sau ${formatRemainingTime(remainingSeconds)}`}
      </div>
    </section>
  )
}
