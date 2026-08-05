import { useEffect, useMemo, useState } from 'react'
import dayjs from 'dayjs'
import { BarChartOutlined, ReloadOutlined } from '@ant-design/icons'
import { Empty, Form } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import type { ListCardColumn } from '@/components/ListCardTable'
import PageSectionHeader from '@/components/PageSectionHeader'
import StatisticCard, { type StatisticCardTone } from '@/components/StatisticCard'
import { useGetLinkQuotaStatisticsQuery } from '@/services/linkQuota.service'
import type { LinkQuotaSavedData } from '@/types/linkQuota.type'
import { formatDate } from '@/utils/formatDate'
import { useDeferredRenderValue } from '@/hooks/useDeferredRenderValue'
import PageSkeleton from '@/components/PageSkeleton'
import { getProgressStatus, ProgressBar, ProgressPercentBadge } from '@/components/ProgressIndicator'
import LinkQuotaSavedDataTable from './_components/LinkQuotaSavedDataTable'
import './statistics.css'

const getToday = () => dayjs().format('YYYY-MM-DD')

export default function LinkQuotaStatisticsPage() {
  const [dateForm] = Form.useForm()
  const [selectedDate, setSelectedDate] = useState(getToday)
  const [selectedMode, setSelectedMode] = useState<'all' | 'auto' | 'manual'>('all')
  const [selectedRunType, setSelectedRunType] = useState<'reg' | 'no_reg'>('reg')
  const { data, isLoading, isFetching, refetch } = useGetLinkQuotaStatisticsQuery({
    date: selectedDate,
    mode: selectedRunType === 'no_reg' ? 'auto' : selectedMode,
    runType: selectedRunType,
  })
  const resolvedData = useDeferredRenderValue(data)
  const isPreparingData = isLoading || (Boolean(data) && !resolvedData)

  useEffect(() => {
    let currentDate = getToday()
    const timer = window.setInterval(() => {
      const nextDate = getToday()
      if (nextDate === currentDate) return

      setSelectedDate((value) => {
        if (value !== currentDate) return value
        dateForm.setFieldValue('date', dayjs(nextDate))
        return nextDate
      })
      currentDate = nextDate
    }, 30_000)

    return () => window.clearInterval(timer)
  }, [dateForm])

  const summaryItems: Array<{ label: string; value: number; tone: StatisticCardTone }> = [
    { label: 'Tổng link', value: resolvedData?.totalLinks ?? 0, tone: 'blue' },
    { label: 'Mục tiêu', value: resolvedData?.totalTarget ?? 0, tone: 'violet' },
    { label: 'Đã hoàn thành', value: resolvedData?.totalCompleted ?? 0, tone: 'emerald' },
    { label: 'Đang giữ chỗ', value: resolvedData?.totalReserved ?? 0, tone: 'amber' },
    { label: 'Còn lại', value: resolvedData?.totalRemaining ?? 0, tone: 'cyan' },
  ]

  const columns = useMemo<ListCardColumn<LinkQuotaSavedData>[]>(
    () => [
      {
        title: '#',
        key: 'index',
        width: 64,
        mobile: { visible: true },
        render: (_: unknown, _record, index) => <span className="tabular-nums text-[var(--text-tertiary)]">{index + 1}</span>,
      },
      {
        title: 'Chế độ',
        dataIndex: 'saveMode',
        key: 'saveMode',
        width: 112,
        mobile: { visible: true },
        render: (saveMode: LinkQuotaSavedData['saveMode']) => (
          <Badge tone={saveMode === 'manual' ? 'warning' : 'processing'} className="px-2 py-1">
            {saveMode === 'manual' ? 'Tay' : 'Auto'}
          </Badge>
        ),
      },
      {
        title: 'Dữ liệu',
        dataIndex: 'data',
        key: 'data',
        mobile: { visible: true, className: 'min-[420px]:col-span-2' },
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value}</div>,
      },
      {
        title: 'Tài khoản',
        dataIndex: 'account',
        key: 'account',
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value || '--'}</div>,
      },
      {
        title: 'Mật khẩu',
        dataIndex: 'password',
        key: 'password',
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value || '--'}</div>,
      },
      {
        title: 'Thiết bị',
        dataIndex: 'deviceId',
        key: 'deviceId',
        width: 224,
        render: (value: string) => <div className="break-all font-semibold text-[var(--text-primary)]">{value || '--'}</div>,
      },
      {
        title: 'Thời gian',
        dataIndex: 'createdAt',
        key: 'createdAt',
        width: 208,
        render: (value: string) => (
          <div className="whitespace-nowrap font-semibold text-[var(--text-primary)]">{formatDate(value, 'date-time') || '--'}</div>
        ),
      },
    ],
    [],
  )

  return (
    <div className="link-quota-statistics-page flex flex-col gap-5">
      <PageSectionHeader
        icon={<BarChartOutlined />}
        title="Thống kê LinkQuota"
        description="Hiển thị toàn bộ dữ liệu trong file LinkQuota theo ngày."
        actions={
          <>
            <Form form={dateForm} initialValues={{ date: dayjs() }} className="w-full sm:min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="date"
                label="Ngày thống kê"
                type="date"
                style={STYLES.DEFAULT}
                config={{ allowClear: false, date: { format: 'DD/MM/YYYY' } }}
                onChange={(value) => setSelectedDate(formatDate(value, 'ymd-dash') || getToday())}
              />
            </Form>
            <Form initialValues={{ runType: 'reg' }} className="w-full sm:min-w-[180px] lg:w-[200px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="runType"
                label="Loại lượt"
                type="select"
                style={STYLES.DEFAULT}
                options={[
                  { label: 'REG', value: 'reg' },
                  { label: 'NO REG', value: 'no_reg' },
                ]}
                onChange={(value) => setSelectedRunType(value === 'no_reg' ? 'no_reg' : 'reg')}
              />
            </Form>
            {selectedRunType === 'reg' && (
              <Form initialValues={{ mode: 'all' }} className="w-full sm:min-w-[180px] lg:w-[200px] [&_.ant-form-item]:!mb-0">
                <FloatingField
                  name="mode"
                  label="Chế độ lưu"
                  type="select"
                  style={STYLES.DEFAULT}
                  options={[
                    { label: 'Tất cả', value: 'all' },
                    { label: 'Auto', value: 'auto' },
                    { label: 'Bằng tay', value: 'manual' },
                  ]}
                  onChange={(value) => setSelectedMode((value as 'all' | 'auto' | 'manual') || 'all')}
                />
              </Form>
            )}
            <ActionButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
              Làm mới
            </ActionButton>
          </>
        }
      />

      {!isPreparingData && (
        <section className="grid grid-cols-1 gap-4 min-[420px]:grid-cols-2 md:grid-cols-3 2xl:grid-cols-5">
          {summaryItems.map((item) => (
            <StatisticCard key={item.label} label={item.label} value={item.value} tone={item.tone} badge="Quota" />
          ))}
        </section>
      )}

      {isPreparingData ? (
        <PageSkeleton />
      ) : !resolvedData?.links.length ? (
        <div className="flex min-h-[360px] items-center justify-center rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <Empty description={`Không có dữ liệu LinkQuota ngày ${formatDate(selectedDate, 'dmy')}`} />
        </div>
      ) : selectedRunType === 'no_reg' ? (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
          {resolvedData.links.map((link, linkIndex) => {
            return (
              <section
                key={link.url}
                className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]"
              >
                <div className="flex min-w-0 items-start justify-between gap-3">
                  <div className="min-w-0">
                    <div className="text-xs font-semibold uppercase tracking-wide text-blue-600">Link {linkIndex + 1}</div>
                    <div className="mt-1 break-all font-mono text-sm font-semibold text-[var(--text-primary)]">{link.url}</div>
                  </div>
                  <ProgressPercentBadge completed={link.completed} target={link.target} />
                </div>

                <ProgressBar completed={link.completed} target={link.target} />

                <div className="grid grid-cols-2 gap-3 min-[420px]:grid-cols-4 md:grid-cols-2 xl:grid-cols-4">
                  {[
                    { label: 'Mục tiêu', value: link.target, className: 'border-violet-200 bg-violet-50 text-violet-950' },
                    { label: 'Hoàn thành', value: link.completed, className: 'border-emerald-200 bg-emerald-50 text-emerald-950' },
                    { label: 'Giữ chỗ', value: link.reserved, className: 'border-amber-200 bg-amber-50 text-amber-950' },
                    { label: 'Còn lại', value: link.remaining, className: 'border-blue-200 bg-blue-50 text-blue-950' },
                  ].map((item) => (
                    <div key={item.label} className={`rounded-xl border p-3 text-center ${item.className}`}>
                      <div className="text-xs text-[var(--text-tertiary)]">{item.label}</div>
                      <div className="mt-1 text-lg font-bold tabular-nums">{item.value}</div>
                    </div>
                  ))}
                </div>
              </section>
            )
          })}
        </div>
      ) : (
        <div className="flex flex-col gap-5">
          {resolvedData.links.map((link, linkIndex) => {
            const progress = getProgressStatus(link.completed, link.target)

            return (
              <section
                key={link.url}
                className="overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]"
              >
                <div className={`border-b border-[#AAD6FF] p-4 ${progress.surfaceClassName}`}>
                  <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
                    <div className="min-w-0">
                      <div className="text-xs font-semibold uppercase tracking-wide text-blue-600">Link {linkIndex + 1}</div>
                      <div className="mt-1 break-all font-mono text-sm font-semibold text-[var(--text-primary)]">{link.url}</div>
                    </div>
                    <div className="flex flex-wrap gap-2">
                      <Badge tone="default">Mục tiêu: {link.target}</Badge>
                      <Badge tone="success">Hoàn thành: {link.completed}</Badge>
                      <Badge tone="warning">Giữ chỗ: {link.reserved}</Badge>
                      <Badge tone="processing">Còn: {link.remaining}</Badge>
                      <ProgressPercentBadge completed={link.completed} target={link.target} />
                    </div>
                  </div>

                  <ProgressBar completed={link.completed} target={link.target} className="mt-3" />
                </div>

                {link.savedData.length === 0 ? (
                  <div className="p-8">
                    <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Liên kết chưa có dữ liệu đã lưu" />
                  </div>
                ) : (
                  <LinkQuotaSavedDataTable
                    key={`${selectedDate}:${selectedMode}:${selectedRunType}:${link.url}`}
                    columns={columns}
                    dataSource={link.savedData}
                  />
                )}
              </section>
            )
          })}
        </div>
      )}
    </div>
  )
}
