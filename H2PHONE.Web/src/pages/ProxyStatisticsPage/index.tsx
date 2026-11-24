import { useMemo, useState } from 'react'
import dayjs from 'dayjs'
import { BarChartOutlined, ReloadOutlined } from '@ant-design/icons'
import { Empty, Form, Table } from 'antd'
import ActionButton from '@/components/ActionButton'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import PageSectionHeader from '@/components/PageSectionHeader'
import PageSkeleton from '@/components/PageSkeleton'
import StatisticCard from '@/components/StatisticCard'
import ListCardTable, { type ListCardColumn } from '@/components/ListCardTable'
import WrapTable from '@/components/WrapTable'
import TablePagination from '@/components/TablePagination'
import { useClientPagination } from '@/hooks/useClientPagination'
import { useGetProxyHistoryQuery, useRetryProxyGeoMutation } from '@/services/proxyHistory.service'
import type { ProxyHistoryEntry } from '@/types/proxyHistory.type'
import { formatDate } from '@/utils/formatDate'
import './statistics.css'

type ProxyRow = ProxyHistoryEntry & { key: string }

export default function ProxyStatisticsPage() {
  const [selectedDate, setSelectedDate] = useState(() => dayjs().format('YYYY-MM-DD'))
  const { data = [], isLoading, isFetching, isError, refetch } = useGetProxyHistoryQuery(selectedDate, { pollingInterval: 5000 })
  const [retryGeo, { isLoading: isRetryingGeo }] = useRetryProxyGeoMutation()
  const hasGeoFailures = data.some((entry) => entry.geoLookupAttempted && !entry.isp && !entry.country)
  const rows = useMemo<ProxyRow[]>(() => data.map((entry, index) => ({ ...entry, key: `${entry.createdAt}-${entry.ip}-${index}` })).reverse(), [data])
  const { currentPage, pageSize, pageData, showPagination, handlePageChange } = useClientPagination(rows)
  const providerCount = new Set(data.map((entry) => entry.provider).filter(Boolean)).size
  const ispStats = useMemo(() => {
    const groups = new Map<string, { name: string; count: number }>()
    for (const entry of data) {
      const name = entry.isp.trim() || 'Chưa xác định'
      const key = name.toLocaleLowerCase('vi')
      const group = groups.get(key)
      if (group) group.count += 1
      else groups.set(key, { name, count: 1 })
    }
    return [...groups.values()].sort((left, right) =>
      right.count - left.count || left.name.localeCompare(right.name, 'vi'))
  }, [data])
  const ispCount = ispStats.filter((group) => group.name !== 'Chưa xác định').length
  const locationCount = data.filter((entry) => entry.city || entry.region || entry.country).length
  const columns: ListCardColumn<ProxyRow>[] = [
    { title: 'Thời gian', dataIndex: 'createdAt', key: 'createdAt', render: (value: string) => formatDate(value, 'date-time') || '—', mobile: { visible: true } },
    { title: 'IP/host', dataIndex: 'ip', key: 'ip', render: (value: string) => <span className="break-all font-semibold">{value}</span>, mobile: { visible: true } },
    { title: 'Nhà cung cấp', dataIndex: 'provider', key: 'provider', render: (value: string) => value || 'Không lưu trong lịch sử cũ' },
    { title: 'Nhà mạng', dataIndex: 'isp', key: 'isp', render: (value: string, entry) => value || (entry.geoLookupAttempted ? 'Không tra cứu được' : 'Đang tra cứu…') },
    { title: 'Vị trí', key: 'location', render: (_, entry) => [entry.city, entry.region, entry.country].filter(Boolean).join(', ') || (entry.geoLookupAttempted ? 'Không tra cứu được' : 'Đang tra cứu…') },
  ]

  return (
    <div className="proxy-statistics-page flex min-w-0 flex-col gap-5">
      <PageSectionHeader
        icon={<BarChartOutlined />}
        title="Thống kê proxy"
        description="Lịch sử IP/host máy chủ proxy theo ngày."
        actions={
          <>
            <Form initialValues={{ date: dayjs() }} className="w-full sm:min-w-[220px] lg:w-[240px] [&_.ant-form-item]:!mb-0">
              <FloatingField
                name="date"
                label="Ngày thống kê"
                type="date"
                style={STYLES.DEFAULT}
                config={{ allowClear: false, date: { format: 'DD/MM/YYYY' } }}
                onChange={(value) => {
                  handlePageChange(1, pageSize)
                  setSelectedDate(formatDate(value, 'ymd-dash') || dayjs().format('YYYY-MM-DD'))
                }}
              />
            </Form>
            <ActionButton icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Làm mới</ActionButton>
            {hasGeoFailures && <ActionButton variant="secondary" loading={isRetryingGeo} onClick={() => retryGeo(selectedDate)}>Tra cứu lại IP</ActionButton>}
          </>
        }
      />
      {isLoading ? <PageSkeleton /> : (
        <>
          <section className="grid grid-cols-1 gap-4 min-[420px]:grid-cols-2 xl:grid-cols-4">
            <StatisticCard label="Lượt lấy proxy" value={data.length} tone="blue" badge="Proxy" />
            <StatisticCard label="Nhà cung cấp" value={providerCount} tone="violet" badge="Provider" />
            <StatisticCard label="Số ISP" value={ispCount} tone="cyan" badge="ISP" />
            <StatisticCard label="Có vị trí" value={locationCount} tone="emerald" badge="Địa lý" />
          </section>
          {ispStats.length > 0 && (
            <section className="flex flex-col gap-4">
              <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">Số proxy theo ISP</h3>
              <div className="grid grid-cols-1 gap-4 min-[420px]:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4">
                {ispStats.map(({ name, count }) => (
                  <StatisticCard
                    key={name.toLocaleLowerCase('vi')}
                    label={name}
                    value={count}
                    badge="Proxy"
                    tone={name === 'Chưa xác định' ? 'amber' : 'blue'}
                    className="min-w-0 break-words"
                  />
                ))}
              </div>
            </section>
          )}
          {isError ? <div className="text-red-600">Không tải được lịch sử proxy.</div> : (
            <>
              <div className="md:hidden">
                <ListCardTable columns={columns} dataSource={pageData} rowKey="key" emptyText={`Không có proxy ngày ${formatDate(selectedDate, 'dmy')}`} />
                {showPagination && <TablePagination current={currentPage} pageSize={pageSize} total={rows.length} onChange={handlePageChange} className="mt-3 rounded-2xl !border-t-0" />}
              </div>
              <div className="hidden md:block">
                <WrapTable>
                  <Table className="app-table proxy-table" columns={columns} dataSource={pageData} rowKey="key" scroll={{ x: 760 }} pagination={false} locale={{ emptyText: <Empty description={`Không có proxy ngày ${formatDate(selectedDate, 'dmy')}`} /> }} />
                  {showPagination && <TablePagination current={currentPage} pageSize={pageSize} total={rows.length} onChange={handlePageChange} />}
                </WrapTable>
              </div>
            </>
          )}
        </>
      )}
    </div>
  )
}
