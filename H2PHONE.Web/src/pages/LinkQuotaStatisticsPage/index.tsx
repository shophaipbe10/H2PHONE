import { useState } from 'react'
import dayjs from 'dayjs'
import { BarChartOutlined, ReloadOutlined } from '@ant-design/icons'
import { Empty, Form, Spin, Table } from 'antd'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'
import ListCardTable, { type ListCardColumn } from '@/components/ListCardTable'
import PageSectionHeader from '@/components/PageSectionHeader'
import StatisticCard, { type StatisticCardTone } from '@/components/StatisticCard'
import { useGetLinkQuotaStatisticsQuery } from '@/services/linkQuota.service'
import type { LinkQuotaSavedData } from '@/types/linkQuota.type'
import { formatDate } from '@/utils/formatDate'
import './statistics.css'

const today = dayjs().format('YYYY-MM-DD')

export default function LinkQuotaStatisticsPage() {
  const [selectedDate, setSelectedDate] = useState(today)
  const [selectedMode, setSelectedMode] = useState<'all' | 'auto' | 'manual'>('all')
  const [selectedRunType, setSelectedRunType] = useState<'reg' | 'no_reg'>('reg')
  const { data, isLoading, isFetching, refetch } = useGetLinkQuotaStatisticsQuery({
    date: selectedDate,
    mode: selectedRunType === 'no_reg' ? 'auto' : selectedMode,
    runType: selectedRunType,
  })

  const summaryItems: Array<{ label: string; value: number; tone: StatisticCardTone }> = [
    { label: 'Tổng link', value: data?.totalLinks ?? 0, tone: 'blue' },
    { label: 'Mục tiêu', value: data?.totalTarget ?? 0, tone: 'violet' },
    { label: 'Đã hoàn thành', value: data?.totalCompleted ?? 0, tone: 'emerald' },
    { label: 'Đang giữ chỗ', value: data?.totalReserved ?? 0, tone: 'amber' },
    { label: 'Còn lại', value: data?.totalRemaining ?? 0, tone: 'cyan' },
  ]

  const columns: ListCardColumn<LinkQuotaSavedData>[] = [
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
      render: (value: string) => <span className="break-all font-mono text-xs text-[var(--text-primary)]">{value}</span>,
    },
    {
      title: 'Tài khoản',
      dataIndex: 'account',
      key: 'account',
      render: (value: string) => <span className="break-all font-mono text-xs text-[var(--text-primary)]">{value || '--'}</span>,
    },
    {
      title: 'Mật khẩu',
      dataIndex: 'password',
      key: 'password',
      render: (value: string) => <span className="break-all font-mono text-xs text-[var(--text-primary)]">{value || '--'}</span>,
    },
    {
      title: 'Thiết bị',
      dataIndex: 'deviceId',
      key: 'deviceId',
      width: 224,
      render: (value: string) => <span className="font-mono text-xs text-[var(--text-secondary)]">{value || '--'}</span>,
    },
    {
      title: 'Thời gian',
      dataIndex: 'createdAt',
      key: 'createdAt',
      width: 208,
      render: (value: string) => (
        <span className="whitespace-nowrap text-[var(--text-secondary)]">{formatDate(value, 'date-time') || '--'}</span>
      ),
    },
  ]

  return (
    <div className="link-quota-statistics-page flex flex-col gap-5">
      <PageSectionHeader
        icon={<BarChartOutlined />}
        title="Thống kê LinkQuota"
        description="Hiển thị toàn bộ dữ liệu trong file LinkQuota theo ngày."
        actions={
          <>
            <Form initialValues={{ date: dayjs() }} className="w-full sm:min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="date"
                label="Ngày thống kê"
                type="date"
                style={STYLES.DEFAULT}
                config={{ allowClear: false, date: { format: 'DD/MM/YYYY' } }}
                onChange={(value) => setSelectedDate(formatDate(value, 'ymd-dash') || today)}
              />
            </Form>
            <Form initialValues={{ runType: 'reg' }} className="w-full sm:min-w-[180px] lg:w-[200px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="runType"
                label="Loại lượt"
                type="select"
                style={STYLES.DEFAULT}
                options={[
                  { label: 'Reg', value: 'reg' },
                  { label: 'No Reg', value: 'no_reg' },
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
            <GradientButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>
              Làm mới
            </GradientButton>
          </>
        }
      />

      <section className="grid grid-cols-1 gap-4 min-[420px]:grid-cols-2 lg:grid-cols-5">
        {summaryItems.map((item) => (
          <StatisticCard key={item.label} label={item.label} value={item.value} tone={item.tone} badge="Quota" />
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
      ) : selectedRunType === 'no_reg' ? (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
          {data.links.map((link, linkIndex) => {
            const percent = link.target > 0 ? Math.min(100, Math.round((link.completed / link.target) * 100)) : 0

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
                  <Badge tone={link.remaining === 0 ? 'success' : 'processing'} className="shrink-0">
                    {percent}%
                  </Badge>
                </div>

                <div className="h-2 overflow-hidden rounded-full bg-blue-100">
                  <div className="h-full rounded-full bg-blue-600" style={{ width: `${percent}%` }} />
                </div>

                <div className="grid grid-cols-2 gap-3 min-[420px]:grid-cols-4 md:grid-cols-2 xl:grid-cols-4">
                  {[
                    { label: 'Mục tiêu', value: link.target },
                    { label: 'Hoàn thành', value: link.completed },
                    { label: 'Giữ chỗ', value: link.reserved },
                    { label: 'Còn lại', value: link.remaining },
                  ].map((item) => (
                    <div key={item.label} className="rounded-xl border border-[#AAD6FF] bg-blue-50 p-3 text-center">
                      <div className="text-xs text-[var(--text-tertiary)]">{item.label}</div>
                      <div className="mt-1 text-lg font-bold tabular-nums text-[var(--text-primary)]">{item.value}</div>
                    </div>
                  ))}
                </div>
              </section>
            )
          })}
        </div>
      ) : (
        <div className="flex flex-col gap-5">
          {data.links.map((link, linkIndex) => {
            const percent = link.target > 0 ? Math.min(100, Math.round((link.completed / link.target) * 100)) : 0

            return (
              <section
                key={link.url}
                className="overflow-hidden rounded-3xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]"
              >
                <div className="border-b border-[#AAD6FF] bg-blue-50 p-4">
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
                    </div>
                  </div>

                  <div className="mt-3 h-2 overflow-hidden rounded-full bg-blue-100">
                    <div className="h-full rounded-full bg-blue-600" style={{ width: `${percent}%` }} />
                  </div>
                </div>

                {link.savedData.length === 0 ? (
                  <div className="p-8">
                    <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Liên kết chưa có dữ liệu đã lưu" />
                  </div>
                ) : (
                  <div className="p-3 md:p-0">
                    <div className="link-quota-table-shell hidden md:block">
                      <Table
                        className="link-quota-data-table"
                        rowKey={(record) => `${record.data}:${record.deviceId}:${record.createdAt}`}
                        columns={columns}
                        dataSource={link.savedData}
                        pagination={false}
                        scroll={{ x: 1120, y: 600 }}
                        locale={{ emptyText: <Empty description="Liên kết chưa có dữ liệu đã lưu" /> }}
                      />
                    </div>

                    <ListCardTable
                      rowKey={(record) => `${record.data}:${record.deviceId}:${record.createdAt}`}
                      columns={columns}
                      dataSource={link.savedData}
                      emptyText="Liên kết chưa có dữ liệu đã lưu"
                    />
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
