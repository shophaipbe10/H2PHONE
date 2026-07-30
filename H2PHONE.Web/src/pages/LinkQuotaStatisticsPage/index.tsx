import { useState } from 'react'
import dayjs from 'dayjs'
import { BarChartOutlined, ReloadOutlined } from '@ant-design/icons'
import { Empty, Form, Spin } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import { useGetLinkQuotaStatisticsQuery } from '@/services/linkQuota.service'
import { formatDate } from '@/utils/formatDate'
import './statistics.css'

const today = dayjs().format('YYYY-MM-DD')

export default function LinkQuotaStatisticsPage() {
  const [selectedDate, setSelectedDate] = useState(today)
  const { data, isLoading, isFetching, refetch } = useGetLinkQuotaStatisticsQuery(selectedDate)

  const summaryItems = [
    { label: 'Tổng link', value: data?.totalLinks ?? 0, tone: 'blue' },
    { label: 'Target', value: data?.totalTarget ?? 0, tone: 'default' },
    { label: 'Đã hoàn thành', value: data?.totalCompleted ?? 0, tone: 'success' },
    { label: 'Đang giữ chỗ', value: data?.totalReserved ?? 0, tone: 'warning' },
    { label: 'Còn lại', value: data?.totalRemaining ?? 0, tone: 'processing' },
  ]

  return (
    <div className="link-quota-statistics-page flex flex-col gap-5">
      <section className="rounded-3xl border border-[#AAD6FF] bg-white p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-blue-600 text-lg text-white">
              <BarChartOutlined />
            </div>
            <div>
              <h2 className="m-0 text-xl font-bold text-[var(--text-primary)]">Thống kê LinkQuota</h2>
              <div className="mt-1 text-sm text-[var(--text-tertiary)]">Hiển thị toàn bộ dữ liệu trong file LinkQuota theo ngày.</div>
            </div>
          </div>

          <div className="flex w-full items-center gap-3 lg:w-auto">
            <Form initialValues={{ date: dayjs() }} className="w-full min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="date"
                label="Ngày thống kê"
                type="date"
                style={STYLES.DEFAULT}
                config={{ allowClear: false, date: { format: 'DD/MM/YYYY' } }}
                onChange={(value) => setSelectedDate(formatDate(value, 'ymd-dash') || today)}
              />
            </Form>
            <GradientButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
              Làm mới
            </GradientButton>
          </div>
        </div>
      </section>

      <section className="grid grid-cols-2 gap-4 lg:grid-cols-5">
        {summaryItems.map((item) => (
          <div key={item.label} className="rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
            <div className="text-xs font-medium text-[var(--text-tertiary)]">{item.label}</div>
            <div className="mt-2 flex items-center justify-between gap-2">
              <div className="text-2xl font-bold tabular-nums text-[var(--text-primary)]">{item.value}</div>
              <Badge tone={item.tone}>Quota</Badge>
            </div>
          </div>
        ))}
      </section>

      {isLoading ? (
        <div className="flex min-h-[360px] items-center justify-center rounded-3xl border border-[#AAD6FF] bg-white">
          <Spin size="large" />
        </div>
      ) : !data?.links.length ? (
        <div className="flex min-h-[360px] items-center justify-center rounded-3xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <Empty description={`Không có dữ liệu LinkQuota ngày ${formatDate(selectedDate, 'dmy')}`} />
        </div>
      ) : (
        <div className="flex flex-col gap-5">
          {data.links.map((link, linkIndex) => {
            const percent = link.target > 0 ? Math.min(100, Math.round((link.completed / link.target) * 100)) : 0

            return (
              <section key={link.url} className="overflow-hidden rounded-3xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
                <div className="border-b border-[#AAD6FF] bg-blue-50 p-4">
                  <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
                    <div className="min-w-0">
                      <div className="text-xs font-semibold uppercase tracking-wide text-blue-600">Link {linkIndex + 1}</div>
                      <div className="mt-1 break-all font-mono text-sm font-semibold text-[var(--text-primary)]">{link.url}</div>
                    </div>
                    <div className="flex flex-wrap gap-2">
                      <Badge tone="default">Target: {link.target}</Badge>
                      <Badge tone="success">Hoàn thành: {link.completed}</Badge>
                      <Badge tone="warning">Giữ chỗ: {link.reserved}</Badge>
                      <Badge tone="processing">Còn: {link.remaining}</Badge>
                    </div>
                  </div>

                  <div className="mt-3 h-2 overflow-hidden rounded-full bg-blue-100">
                    <div className="h-full rounded-full bg-blue-600" style={{ width: `${percent}%` }} />
                  </div>
                </div>

                {link.savedData.length === 0 ? (
                  <div className="p-8">
                    <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Link chưa có savedData" />
                  </div>
                ) : (
                  <div className="overflow-x-auto">
                    <table className="link-quota-data-table w-full min-w-[1120px] border-collapse text-left text-sm">
                      <thead>
                        <tr>
                          <th className="w-16">#</th>
                          <th>Data</th>
                          <th>Tài khoản</th>
                          <th>Mật khẩu</th>
                          <th className="w-56">Device</th>
                          <th className="w-52">Thời gian</th>
                        </tr>
                      </thead>
                      <tbody>
                        {link.savedData.map((record, recordIndex) => (
                          <tr key={`${record.data}:${record.deviceId}:${record.createdAt}`}>
                            <td className="tabular-nums text-[var(--text-tertiary)]">{recordIndex + 1}</td>
                            <td className="break-all font-mono text-xs text-[var(--text-primary)]">{record.data}</td>
                            <td className="break-all font-mono text-xs text-[var(--text-primary)]">{record.account || '--'}</td>
                            <td className="break-all font-mono text-xs text-[var(--text-primary)]">{record.password || '--'}</td>
                            <td className="font-mono text-xs text-[var(--text-secondary)]">{record.deviceId || '--'}</td>
                            <td className="whitespace-nowrap text-[var(--text-secondary)]">{formatDate(record.createdAt, 'date-time') || '--'}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>
            )
          })}
        </div>
      )}
    </div>
  )
}
